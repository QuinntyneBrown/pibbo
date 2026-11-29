using System.Text.Json;
using FluentValidation;
using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Content;
using Pibbo.Domain.Documents;

namespace Pibbo.Application.Administration;

/// <summary>
/// Saves one document into the draft, checked as the draft it would leave. <see cref="IfMatch"/>
/// holds the tags of the <c>If-Match</c> header, or null when there was none.
/// </summary>
public sealed record SaveDocumentCommand(string Id, string? Kind, JsonElement Body, IReadOnlyList<string>? IfMatch, string By)
    : IRequest<ChangeResult<DraftDocument>>;

public sealed class SaveDocumentCommandValidator : AbstractValidator<SaveDocumentCommand>
{
    public SaveDocumentCommandValidator()
    {
        RuleFor(command => command.Id).ContentId().OverridePropertyName("id");
        RuleFor(command => command.Kind).NotEmpty().OverridePropertyName("kind").WithMessage("A document names its kind.");
        RuleFor(command => command.Body.ValueKind)
            .Equal(JsonValueKind.Object)
            .OverridePropertyName("body")
            .WithMessage("A document's body is a JSON object.");
    }
}

public sealed class SaveDocumentCommandHandler(IDraftStore drafts, ContentModel model, TimeProvider clock)
    : IRequestHandler<SaveDocumentCommand, ChangeResult<DraftDocument>>
{
    public async Task<ChangeResult<DraftDocument>> Handle(SaveDocumentCommand request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ChangeResult<DraftDocument>.Of(ChangeOutcome.Unavailable);
        }

        var document = new ContentDocument(request.Id, request.Kind!, request.Body);
        return await DraftWrites.WriteAsync(
            drafts,
            draft =>
            {
                var current = draft.Find(request.Id);
                if (Preconditions.Check(current, request.IfMatch, required: true) is { } refused)
                {
                    return DraftPlan<DraftDocument>.Refuse(ChangeResult<DraftDocument>.Of(refused));
                }

                var problems = kinds.Checker.Check(draft.ToSet().With([document], []));
                if (problems.Count > 0)
                {
                    return DraftPlan<DraftDocument>.Refuse(ChangeResult<DraftDocument>.Refused(problems, new HashSet<string> { request.Id }));
                }

                var saved = new DraftDocument(document, request.By, clock.GetUtcNow());
                return DraftPlan<DraftDocument>.Write(
                    DraftChange.Documents([saved], []),
                    current is null ? ChangeResult<DraftDocument>.Created(saved) : ChangeResult<DraftDocument>.Done(saved));
            },
            cancellationToken);
    }
}

/// <summary>Removes one document from the draft, unless another document still refers into it.</summary>
public sealed record RemoveDocumentCommand(string Id, IReadOnlyList<string>? IfMatch, string By) : IRequest<ChangeResult<string>>;

public sealed class RemoveDocumentCommandValidator : AbstractValidator<RemoveDocumentCommand>
{
    public RemoveDocumentCommandValidator() => RuleFor(command => command.Id).ContentId().OverridePropertyName("id");
}

public sealed class RemoveDocumentCommandHandler(IDraftStore drafts, ContentModel model)
    : IRequestHandler<RemoveDocumentCommand, ChangeResult<string>>
{
    public async Task<ChangeResult<string>> Handle(RemoveDocumentCommand request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ChangeResult<string>.Of(ChangeOutcome.Unavailable);
        }

        return await DraftWrites.WriteAsync(
            drafts,
            draft =>
            {
                var current = draft.Find(request.Id);
                if (current is null)
                {
                    return DraftPlan<string>.Refuse(ChangeResult<string>.Of(ChangeOutcome.NotFound));
                }

                if (Preconditions.Check(current, request.IfMatch, required: true) is { } refused)
                {
                    return DraftPlan<string>.Refuse(ChangeResult<string>.Of(refused));
                }

                // The removed document has no body left to be wrong: any problem is in one that uses it.
                var problems = kinds.Checker.Check(draft.ToSet().With([], [request.Id]));
                return problems.Count > 0
                    ? DraftPlan<string>.Refuse(ChangeResult<string>.Refused(problems, new HashSet<string>()))
                    : DraftPlan<string>.Write(DraftChange.Documents([], [request.Id]), ChangeResult<string>.Done(request.Id));
            },
            cancellationToken);
    }
}
