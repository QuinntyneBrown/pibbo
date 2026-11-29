using FluentValidation;
using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Administration;
using Pibbo.Application.Content;

namespace Pibbo.Application.Releases;

/// <summary>
/// Publishes the draft as the next release, served from the next request on. It is checked once
/// more, since the kinds or the files may have changed under a draft that passed.
/// </summary>
public sealed record PublishReleaseCommand(string? Note, string By) : IRequest<ChangeResult<ReleaseSummary>>
{
    public const int MaxNote = 200;
}

public sealed class PublishReleaseCommandValidator : AbstractValidator<PublishReleaseCommand>
{
    public PublishReleaseCommandValidator() => RuleFor(command => command.Note).Note(PublishReleaseCommand.MaxNote).OverridePropertyName("note");
}

public sealed class PublishReleaseCommandHandler(
    IDraftStore drafts,
    IReleaseStore releases,
    IBlobStore blobs,
    ContentModel model,
    TimeProvider clock) : IRequestHandler<PublishReleaseCommand, ChangeResult<ReleaseSummary>>
{
    public async Task<ChangeResult<ReleaseSummary>> Handle(PublishReleaseCommand request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ChangeResult<ReleaseSummary>.Of(ChangeOutcome.Unavailable);
        }

        for (var attempt = 0; attempt < DraftWrites.Attempts; attempt++)
        {
            var draft = await drafts.ReadAsync(cancellationToken);
            var current = await releases.CurrentAsync(cancellationToken);

            // A file the library names but whose bytes are gone counts as missing.
            var named = DraftServing.Named(kinds, draft);
            var lost = new List<string>();
            foreach (var asset in draft.Assets.Where(asset => named.Contains(asset.Path)))
            {
                if (!await blobs.ExistsAsync(asset.Hash, cancellationToken))
                {
                    lost.Add(asset.Path);
                }
            }

            var problems = kinds.Checker.Check(draft.ToSet().WithAssets([], lost));
            if (problems.Count > 0)
            {
                return new ChangeResult<ReleaseSummary>(ChangeOutcome.Invalid, Problems: problems);
            }

            var number = (current?.Number ?? 0) + 1;
            var release = Releases.Build(
                number,
                draft.Documents.Select(document => document.Document),
                draft.Assets.Where(asset => named.Contains(asset.Path)),
                request.By,
                clock.GetUtcNow(),
                request.Note ?? string.Empty);
            if (current is not null
                && await releases.ReadAsync(current.Number, cancellationToken) is { } published
                && Same(published, release))
            {
                return ChangeResult<ReleaseSummary>.Of(ChangeOutcome.Unchanged);
            }

            // Another publisher may take the number first: then this one starts again from the new release.
            if (await releases.TryAddAsync(number, release, cancellationToken) is { } added)
            {
                return ChangeResult<ReleaseSummary>.Created(added);
            }
        }

        return ChangeResult<ReleaseSummary>.Of(ChangeOutcome.Conflict);
    }

    /// <summary>Two releases are the same when they hold the same documents with the same ETags and the same paths with the same hashes.</summary>
    private static bool Same(Release published, Release draft) =>
        published.Documents.Select(document => (document.Id, document.ETag))
            .SequenceEqual(draft.Documents.Select(document => (document.Id, document.ETag)))
        && published.Assets.Select(asset => (asset.Path, asset.Hash)).SequenceEqual(draft.Assets.Select(asset => (asset.Path, asset.Hash)));
}

/// <summary>Makes the draft an earlier release's documents and files. It publishes nothing.</summary>
public sealed record RestoreReleaseCommand(int Number, string By) : IRequest<ChangeResult<RestoredRelease>>;

public sealed record RestoredRelease(int Documents, int Assets);

public sealed class RestoreReleaseCommandHandler(IDraftStore drafts, IReleaseStore releases, ContentModel model, TimeProvider clock)
    : IRequestHandler<RestoreReleaseCommand, ChangeResult<RestoredRelease>>
{
    public async Task<ChangeResult<RestoredRelease>> Handle(RestoreReleaseCommand request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ChangeResult<RestoredRelease>.Of(ChangeOutcome.Unavailable);
        }

        if (await releases.ReadAsync(request.Number, cancellationToken) is not { } release)
        {
            return ChangeResult<RestoredRelease>.Of(ChangeOutcome.NotFound);
        }

        // A release that passed when it was published may not pass the kinds read now: then the draft is left as it is.
        var problems = kinds.Checker.Check(new Domain.Documents.ContentSet(release.Documents, release.Assets.Select(asset => asset.Path)));
        if (problems.Count > 0)
        {
            return new ChangeResult<RestoredRelease>(ChangeOutcome.Conflict, Problems: problems);
        }

        // The release's files go back to the hashes it holds. A file in the library that none of its
        // documents names (uploaded and not yet used) is kept, so restoring loses no upload.
        var now = clock.GetUtcNow();
        var change = new DraftChange(
            [.. release.Documents.Select(document => new DraftDocument(document, request.By, now))],
            [],
            [.. release.Assets.Select(asset => new AssetEntry(asset.Path, asset.Hash, asset.ContentType, asset.Size, request.By, now))],
            [],
            ReplaceAllDocuments: true,
            ReplaceAllAssets: false);
        return await DraftWrites.WriteAsync(
            drafts,
            _ => DraftPlan<RestoredRelease>.Write(change, ChangeResult<RestoredRelease>.Done(new RestoredRelease(release.Documents.Count, release.Assets.Count))),
            cancellationToken);
    }
}

/// <summary>One page of releases, newest first, and the number to continue before, or null on the last page.</summary>
public sealed record ReleasePage(IReadOnlyList<ReleaseSummary> Releases, int? Next);

public sealed record ListReleasesQuery(int? Before, int Limit = ListReleasesQuery.DefaultLimit) : IRequest<ContentResult<ReleasePage>>
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;
}

public sealed class ListReleasesQueryValidator : AbstractValidator<ListReleasesQuery>
{
    public ListReleasesQueryValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, ListReleasesQuery.MaxLimit).OverridePropertyName("limit")
            .WithMessage($"A page holds 1 to {ListReleasesQuery.MaxLimit} releases.");
        RuleFor(query => query.Before).GreaterThan(0).OverridePropertyName("before").WithMessage("Before is a release number.");
    }
}

public sealed class ListReleasesQueryHandler(IReleaseStore releases) : IRequestHandler<ListReleasesQuery, ContentResult<ReleasePage>>
{
    public async Task<ContentResult<ReleasePage>> Handle(ListReleasesQuery request, CancellationToken cancellationToken)
    {
        var page = await releases.ListAsync(request.Before, request.Limit + 1, cancellationToken);
        var shown = page.Take(request.Limit).ToArray();
        return ContentResult<ReleasePage>.Found(new ReleasePage(shown, page.Count > request.Limit ? shown[^1].Number : null), string.Empty);
    }
}

public sealed record GetReleaseQuery(int Number) : IRequest<ContentResult<Release>>;

public sealed class GetReleaseQueryHandler(IReleaseStore releases) : IRequestHandler<GetReleaseQuery, ContentResult<Release>>
{
    public async Task<ContentResult<Release>> Handle(GetReleaseQuery request, CancellationToken cancellationToken) =>
        await releases.ReadAsync(request.Number, cancellationToken) is { } release
            ? ContentResult<Release>.Found(release, release.Summary.ETag)
            : ContentResult<Release>.NotFound();
}
