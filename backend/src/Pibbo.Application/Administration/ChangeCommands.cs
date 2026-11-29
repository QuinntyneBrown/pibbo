using System.Text.Json;
using FluentValidation;
using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Content;
using Pibbo.Domain.Documents;

namespace Pibbo.Application.Administration;

/// <summary>A document to save as part of a change, with the ETag it was read with when there is one.</summary>
public sealed record SaveItem(string Id, string? Kind, JsonElement Body, string? IfMatch);

/// <summary>A document to remove as part of a change, with the ETag it was read with when there is one.</summary>
public sealed record RemoveItem(string Id, string? IfMatch);

/// <summary>What a change did: each document saved with its new ETag, and the ids removed.</summary>
public sealed record AppliedChange(IReadOnlyList<ContentDocument> Saved, IReadOnlyList<string> Removed);

/// <summary>What a dry run found.</summary>
public sealed record CheckReport(bool Passes, IReadOnlyList<ContentProblem> Problems);

/// <summary>
/// Saves and removes several documents as one change: all of it or none of it. With
/// <see cref="ReplaceAll"/> the documents saved become the whole draft.
/// </summary>
public sealed record ApplyChangesCommand(IReadOnlyList<SaveItem> Save, IReadOnlyList<RemoveItem> Remove, bool ReplaceAll, string By)
    : IRequest<ChangeResult<AppliedChange>>;

/// <summary>Checks the same change as <see cref="ApplyChangesCommand"/> and saves nothing.</summary>
public sealed record CheckChangesQuery(IReadOnlyList<SaveItem> Save, IReadOnlyList<RemoveItem> Remove, bool ReplaceAll)
    : IRequest<ContentResult<CheckReport>>;

/// <summary>The shape every change shares: well-formed ids, each named once, and a bounded size.</summary>
public static class ChangeRules
{
    public const int MaxDocuments = 200;

    public static void Apply<T>(AbstractValidator<T> validator, Func<T, IReadOnlyList<SaveItem>> save, Func<T, IReadOnlyList<RemoveItem>> remove)
    {
        validator.RuleFor(change => save(change)).NotNull().OverridePropertyName("save")
            .Must(items => items.Count <= MaxDocuments).WithMessage($"A change saves at most {MaxDocuments} documents.");
        validator.RuleFor(change => remove(change)).NotNull().OverridePropertyName("remove")
            .Must(items => items.Count <= MaxDocuments).WithMessage($"A change removes at most {MaxDocuments} documents.");
        validator.RuleForEach(change => save(change)).ChildRules(item =>
        {
            item.RuleFor(saved => saved.Id).ContentId().OverridePropertyName("id");
            item.RuleFor(saved => saved.Kind).NotEmpty().OverridePropertyName("kind").WithMessage("A document names its kind.");
            item.RuleFor(saved => saved.Body.ValueKind).Equal(JsonValueKind.Object).OverridePropertyName("body")
                .WithMessage("A document's body is a JSON object.");
        }).OverridePropertyName("save");
        validator.RuleForEach(change => remove(change)).ChildRules(item =>
            item.RuleFor(removed => removed.Id).ContentId().OverridePropertyName("id")).OverridePropertyName("remove");
        validator.RuleFor(change => change)
            .Must(change => Ids(save(change), remove(change)).Distinct(StringComparer.Ordinal).Count() == Ids(save(change), remove(change)).Count())
            .OverridePropertyName("save")
            .WithMessage("A change names each document once.");
    }

    /// <summary>The set the change would leave, and the ids it removes.</summary>
    public static (ContentSet Set, IReadOnlyList<ContentDocument> Saved, IReadOnlyList<string> Removed) Leave(
        Draft draft,
        IReadOnlyList<SaveItem> save,
        IReadOnlyList<RemoveItem> remove,
        bool replaceAll)
    {
        var saved = save.Select(item => new ContentDocument(item.Id, item.Kind!, item.Body)).ToArray();
        var savedIds = saved.Select(document => document.Id).ToHashSet(StringComparer.Ordinal);

        // An id the draft does not hold is already gone: removing it again does nothing.
        var removed = replaceAll
            ? draft.Documents.Select(document => document.Document.Id).Where(id => !savedIds.Contains(id)).ToArray()
            : remove.Select(item => item.Id).Where(id => draft.Find(id) is not null).ToArray();
        return (draft.ToSet().With(saved, removed), saved, removed);
    }

    private static List<string> Ids(IReadOnlyList<SaveItem>? save, IReadOnlyList<RemoveItem>? remove) =>
        [.. (save ?? []).Select(item => item.Id), .. (remove ?? []).Select(item => item.Id)];
}

public sealed class ApplyChangesCommandValidator : AbstractValidator<ApplyChangesCommand>
{
    public ApplyChangesCommandValidator() => ChangeRules.Apply(this, change => change.Save, change => change.Remove);
}

public sealed class CheckChangesQueryValidator : AbstractValidator<CheckChangesQuery>
{
    public CheckChangesQueryValidator() => ChangeRules.Apply(this, change => change.Save, change => change.Remove);
}

public sealed class ApplyChangesCommandHandler(IDraftStore drafts, ContentModel model, TimeProvider clock)
    : IRequestHandler<ApplyChangesCommand, ChangeResult<AppliedChange>>
{
    public async Task<ChangeResult<AppliedChange>> Handle(ApplyChangesCommand request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ChangeResult<AppliedChange>.Of(ChangeOutcome.Unavailable);
        }

        return await DraftWrites.WriteAsync(
            drafts,
            draft =>
            {
                // Each ifMatch is compared as If-Match is. A document that exists needs one, as PUT and
                // DELETE do, unless the change replaces the whole draft (a pack applied on purpose).
                var outcomes = request.Save.Select(item => (item.Id, item.IfMatch))
                    .Concat(request.Remove.Select(item => (item.Id, item.IfMatch)))
                    .Select(item => Preconditions.Check(draft.Find(item.Id), item.IfMatch is null ? null : [item.IfMatch], required: !request.ReplaceAll))
                    .ToArray();
                if (outcomes.Contains(ChangeOutcome.PreconditionFailed) || outcomes.Contains(ChangeOutcome.PreconditionRequired))
                {
                    return DraftPlan<AppliedChange>.Refuse(ChangeResult<AppliedChange>.Of(
                        outcomes.Contains(ChangeOutcome.PreconditionFailed) ? ChangeOutcome.PreconditionFailed : ChangeOutcome.PreconditionRequired));
                }

                var (set, saved, removed) = ChangeRules.Leave(draft, request.Save, request.Remove, request.ReplaceAll);
                var problems = kinds.Checker.Check(set);
                if (problems.Count > 0)
                {
                    return DraftPlan<AppliedChange>.Refuse(
                        ChangeResult<AppliedChange>.Refused(problems, saved.Select(document => document.Id).ToHashSet(StringComparer.Ordinal)));
                }

                var now = clock.GetUtcNow();
                return DraftPlan<AppliedChange>.Write(
                    DraftChange.Documents([.. saved.Select(document => new DraftDocument(document, request.By, now))], removed, request.ReplaceAll),
                    ChangeResult<AppliedChange>.Done(new AppliedChange(saved, removed)));
            },
            cancellationToken);
    }
}

public sealed class CheckChangesQueryHandler(IDraftStore drafts, ContentModel model)
    : IRequestHandler<CheckChangesQuery, ContentResult<CheckReport>>
{
    public async Task<ContentResult<CheckReport>> Handle(CheckChangesQuery request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ContentResult<CheckReport>.Unavailable();
        }

        var (set, _, _) = ChangeRules.Leave(await drafts.ReadAsync(cancellationToken), request.Save, request.Remove, request.ReplaceAll);
        var problems = kinds.Checker.Check(set);
        return ContentResult<CheckReport>.Found(new CheckReport(problems.Count == 0, problems), string.Empty);
    }
}
