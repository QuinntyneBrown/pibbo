using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Administration;
using Pibbo.Application.Content;
using Pibbo.Domain.Assets;
using Pibbo.Domain.Documents;

namespace Pibbo.Application.Seeding;

/// <summary>The reviewed content pack: its documents, what kept a file from being read as one, and its note.</summary>
public sealed record ContentPack(IReadOnlyList<ContentDocument> Documents, IReadOnlyList<ContentProblem> Problems, string Note)
{
    public const string PublishedBy = "content-pack";
}

/// <summary>
/// Seeds an empty store: the pack is checked, its files are kept, and it becomes the draft and
/// release 1. A store that holds a release, or a draft with staff work in it, is left as it is:
/// the store is where content changes.
/// </summary>
public sealed record SeedContentCommand(ContentPack Pack) : IRequest<SeedResult>;

public enum SeedOutcome
{
    /// <summary>The pack is release 1.</summary>
    Published,

    /// <summary>The store already holds a release; nothing was done.</summary>
    AlreadyHeld,

    /// <summary>The pack (or the kinds) did not pass; nothing was written.</summary>
    Failed,

    /// <summary>No release, but staff have saved to the draft: the pack would replace their work, so nothing was written.</summary>
    DraftHeld,
}

/// <summary>What seeding did, and when it failed, why: each reason names a document, a path and a code, never a value.</summary>
public sealed record SeedResult(SeedOutcome Outcome, IReadOnlyList<string> Reasons, int Documents = 0, int Assets = 0);

public sealed class SeedContentCommandHandler(
    IReleaseStore releases,
    IDraftStore drafts,
    IBlobStore blobs,
    IPackFiles files,
    ContentModel model,
    TimeProvider clock) : IRequestHandler<SeedContentCommand, SeedResult>
{
    public async Task<SeedResult> Handle(SeedContentCommand request, CancellationToken cancellationToken)
    {
        if (await releases.CurrentAsync(cancellationToken) is not null)
        {
            return new SeedResult(SeedOutcome.AlreadyHeld, []);
        }

        if (model.Current is not { } kinds)
        {
            return new SeedResult(
                SeedOutcome.Failed,
                [.. model.Kinds.Problems.Select(problem => $"kind {problem.Kind}:{problem.Path}: {problem.Message}")]);
        }

        if (HoldsStaffWork(await drafts.ReadAsync(cancellationToken)))
        {
            return DraftHeld;
        }

        // Every file a document names, read and typed by its bytes. One that is missing, or is
        // not what its path says, is left out, and the check names it as missing.
        var set = new ContentSet(request.Pack.Documents, []);
        var named = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var document in request.Pack.Documents)
        {
            if (kinds.Catalog.Find(document.Kind) is { } kind)
            {
                named.UnionWith(DocumentAssets.Of(kind, document.Body));
            }
        }

        var now = clock.GetUtcNow();
        var found = new List<(AssetEntry Entry, byte[] Bytes)>();
        foreach (var path in named)
        {
            if (AssetPath.IsWellFormed(path)
                && await files.ReadAsync(path, cancellationToken) is { } bytes
                && MediaType.Sniff(bytes) is { } type
                && type.FitsPath(path))
            {
                found.Add((new AssetEntry(path, ContentHash.OfBytes(bytes), type.ContentType, bytes.Length, ContentPack.PublishedBy, now), bytes));
            }
        }

        set = set.WithAssets(found.Select(file => file.Entry.Path), []);
        var problems = request.Pack.Problems.Concat(kinds.Checker.Check(set)).ToArray();
        if (problems.Length > 0)
        {
            return new SeedResult(SeedOutcome.Failed, [.. problems.Select(problem => $"{problem.Document}:{problem.Path} {problem.Code}: {problem.Message}")]);
        }

        foreach (var (entry, bytes) in found)
        {
            await blobs.SaveAsync(entry.Hash, bytes, cancellationToken);
        }

        var documents = request.Pack.Documents.Select(document => new DraftDocument(document, ContentPack.PublishedBy, now)).ToArray();
        var assets = found.Select(file => file.Entry).ToArray();
        // Checked again in the write itself, so staff work saved since the read above is never replaced.
        var written = await DraftWrites.WriteAsync<bool>(
            drafts,
            draft => HoldsStaffWork(draft)
                ? DraftPlan<bool>.Refuse(ChangeResult<bool>.Of(ChangeOutcome.Unchanged))
                : DraftPlan<bool>.Write(new DraftChange(documents, [], assets, [], ReplaceAllDocuments: true, ReplaceAllAssets: true), ChangeResult<bool>.Done(true)),
            cancellationToken);
        if (written.Outcome == ChangeOutcome.Unchanged)
        {
            return await releases.CurrentAsync(cancellationToken) is null ? DraftHeld : new SeedResult(SeedOutcome.AlreadyHeld, []);
        }

        if (written.Outcome != ChangeOutcome.Done)
        {
            return new SeedResult(SeedOutcome.Failed, ["The draft kept changing while it was seeded."]);
        }

        var release = Releases.Releases.Build(1, request.Pack.Documents, assets, ContentPack.PublishedBy, now, request.Pack.Note);
        return await releases.TryAddAsync(1, release, cancellationToken) is null
            ? new SeedResult(SeedOutcome.AlreadyHeld, [])
            : new SeedResult(SeedOutcome.Published, [], documents.Length, assets.Length);
    }

    private static SeedResult DraftHeld { get; } = new(
        SeedOutcome.DraftHeld,
        ["The draft holds work saved by staff and no release yet: publish the draft to serve it."]);

    /// <summary>
    /// Anything in the draft not written by the pack is staff work. A draft the pack wrote (by a seed
    /// that stopped before release 1) is the pack's own and may be written again.
    /// </summary>
    private static bool HoldsStaffWork(Draft draft) =>
        draft.Documents.Any(document => document.SavedBy != ContentPack.PublishedBy)
        || draft.Assets.Any(asset => asset.UploadedBy != ContentPack.PublishedBy);
}
