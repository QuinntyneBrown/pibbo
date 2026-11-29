using FluentValidation;
using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Administration;
using Pibbo.Application.Content;
using Pibbo.Application.Content.Queries;
using Pibbo.Application.Content.Serving;
using Pibbo.Domain.Assets;
using Pibbo.Domain.Documents;

namespace Pibbo.Application.Assets;

/// <summary>A file of the library, with the documents whose own body names it.</summary>
public sealed record LibraryItem(AssetEntry Asset, IReadOnlyList<string> UsedBy);

/// <summary>One page of the library, and the path to continue after, or null on the last page.</summary>
public sealed record LibraryPage(IReadOnlyList<LibraryItem> Assets, string? Next);

/// <summary>
/// One page of the library in ordinal order of path. <see cref="Folder"/> keeps the paths under
/// it (<c>pictures</c>, or a folder below it such as <c>pictures/count</c>).
/// </summary>
public sealed record ListAssetsQuery(string? Folder, string? After, int Limit = ListAssetsQuery.DefaultLimit) : IRequest<ContentResult<LibraryPage>>
{
    public const int DefaultLimit = 100;
    public const int MaxLimit = 200;
}

public sealed class ListAssetsQueryValidator : AbstractValidator<ListAssetsQuery>
{
    public ListAssetsQueryValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, ListAssetsQuery.MaxLimit).OverridePropertyName("limit")
            .WithMessage($"A page holds 1 to {ListAssetsQuery.MaxLimit} files.");
        RuleFor(query => query.Folder)
            .Must(folder => folder is null || AssetPath.IsWellFormed($"/{folder}/x"))
            .OverridePropertyName("folder")
            .WithMessage("A folder is pictures or recordings, or a folder below one, in lowercase letters, digits, hyphens and underscores.");
        RuleFor(query => query.After)
            .Must(after => after is null || AssetPath.IsWellFormed(after))
            .OverridePropertyName("after")
            .WithMessage("After is the path of a picture or a recording.");
    }
}

public sealed class ListAssetsQueryHandler(IDraftStore drafts, ContentModel model) : IRequestHandler<ListAssetsQuery, ContentResult<LibraryPage>>
{
    public async Task<ContentResult<LibraryPage>> Handle(ListAssetsQuery request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ContentResult<LibraryPage>.Unavailable();
        }

        var draft = await drafts.ReadAsync(cancellationToken);
        var usedBy = UsedBy.Of(kinds, draft);
        var prefix = request.Folder is null ? "/" : $"/{request.Folder}/";
        var page = draft.Assets
            .Where(asset => asset.Path.StartsWith(prefix, StringComparison.Ordinal)
                && (request.After is null || string.CompareOrdinal(asset.Path, request.After) > 0))
            .OrderBy(asset => asset.Path, StringComparer.Ordinal)
            .Take(request.Limit + 1)
            .ToArray();
        var items = page.Take(request.Limit).Select(asset => new LibraryItem(asset, usedBy.GetValueOrDefault(asset.Path) ?? [])).ToArray();
        return ContentResult<LibraryPage>.Found(new LibraryPage(items, page.Length > request.Limit ? items[^1].Asset.Path : null), string.Empty);
    }
}

/// <summary>Which documents use each file: those whose own body names it, read through their kinds.</summary>
public static class UsedBy
{
    public static Dictionary<string, IReadOnlyList<string>> Of(CheckedKinds kinds, Draft draft) =>
        draft.Documents
            .SelectMany(document => (kinds.Catalog.Find(document.Document.Kind) is { } kind ? DocumentAssets.Of(kind, document.Document.Body) : [])
                .Select(path => (Path: path, document.Document.Id)))
            .GroupBy(use => use.Path, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)[.. group.Select(use => use.Id).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
                StringComparer.Ordinal);
}

/// <summary>The bytes the library holds at a path, for staff to hear or see before they are published.</summary>
public sealed record GetDraftAssetQuery(string Path) : IRequest<ContentResult<ServedFile>>;

public sealed class GetDraftAssetQueryHandler(IDraftStore drafts, IBlobStore blobs) : IRequestHandler<GetDraftAssetQuery, ContentResult<ServedFile>>
{
    public async Task<ContentResult<ServedFile>> Handle(GetDraftAssetQuery request, CancellationToken cancellationToken)
    {
        if (!AssetPath.IsWellFormed(request.Path))
        {
            return ContentResult<ServedFile>.NotFound();
        }

        var entry = (await drafts.ReadAsync(cancellationToken)).Asset(request.Path);
        return await ServedFiles.OpenAsync(
            blobs,
            entry is null ? null : new ServedAsset(entry.Path, entry.Hash, entry.Size, entry.ContentType),
            cancellationToken);
    }
}

/// <summary>Takes a path out of the library, unless a document still names it. The bytes stay: a release may hold them.</summary>
public sealed record RemoveAssetCommand(string Path, string By) : IRequest<ChangeResult<string>>;

public sealed class RemoveAssetCommandHandler(IDraftStore drafts, ContentModel model) : IRequestHandler<RemoveAssetCommand, ChangeResult<string>>
{
    public async Task<ChangeResult<string>> Handle(RemoveAssetCommand request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return ChangeResult<string>.Of(ChangeOutcome.Unavailable);
        }

        return await DraftWrites.WriteAsync(
            drafts,
            draft =>
            {
                if (draft.Asset(request.Path) is null)
                {
                    return DraftPlan<string>.Refuse(ChangeResult<string>.Of(ChangeOutcome.NotFound));
                }

                return UsedBy.Of(kinds, draft).TryGetValue(request.Path, out var usedBy)
                    ? DraftPlan<string>.Refuse(ChangeResult<string>.InUse(usedBy))
                    : DraftPlan<string>.Write(DraftChange.Assets([], [request.Path]), ChangeResult<string>.Done(request.Path));
            },
            cancellationToken);
    }
}
