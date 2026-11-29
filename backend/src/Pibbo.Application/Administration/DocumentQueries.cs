using FluentValidation;
using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Content;

namespace Pibbo.Application.Administration;

/// <summary>A document of the draft as listed: <see cref="Changed"/> when the release served holds no such document, or another.</summary>
public sealed record DraftListItem(string Id, string Kind, string ETag, string SavedBy, DateTimeOffset SavedAt, bool Changed);

/// <summary>The draft against the release served: each document, and the ids the release holds that the draft no longer does.</summary>
public sealed record DraftListing(IReadOnlyList<DraftListItem> Documents, IReadOnlyList<string> Removed);

public sealed record ListDraftDocumentsQuery : IRequest<ContentResult<DraftListing>>;

public sealed class ListDraftDocumentsQueryHandler(IDraftStore drafts, IReleaseStore releases)
    : IRequestHandler<ListDraftDocumentsQuery, ContentResult<DraftListing>>
{
    public async Task<ContentResult<DraftListing>> Handle(ListDraftDocumentsQuery request, CancellationToken cancellationToken)
    {
        var draft = await drafts.ReadAsync(cancellationToken);
        var published = await releases.CurrentAsync(cancellationToken) is { } current
            && await releases.ReadAsync(current.Number, cancellationToken) is { } release
                ? release.Documents.ToDictionary(document => document.Id, document => document.ETag, StringComparer.Ordinal)
                : [];
        var listing = new DraftListing(
            [.. draft.Documents.Select(saved => new DraftListItem(
                saved.Document.Id,
                saved.Document.Kind,
                saved.Document.ETag,
                saved.SavedBy,
                saved.SavedAt,
                !published.TryGetValue(saved.Document.Id, out var eTag) || eTag != saved.Document.ETag))],
            [.. published.Keys.Where(id => draft.Find(id) is null).Order(StringComparer.Ordinal)]);
        return ContentResult<DraftListing>.Found(listing, string.Empty);
    }
}

/// <summary>One document of the draft, with its body as saved, for an editor to change and send back with its ETag.</summary>
public sealed record GetDraftDocumentQuery(string Id) : IRequest<ContentResult<DraftDocument>>;

public sealed class GetDraftDocumentQueryValidator : AbstractValidator<GetDraftDocumentQuery>
{
    public GetDraftDocumentQueryValidator() => RuleFor(query => query.Id).ContentId().OverridePropertyName("id");
}

public sealed class GetDraftDocumentQueryHandler(IDraftStore drafts) : IRequestHandler<GetDraftDocumentQuery, ContentResult<DraftDocument>>
{
    public async Task<ContentResult<DraftDocument>> Handle(GetDraftDocumentQuery request, CancellationToken cancellationToken) =>
        (await drafts.ReadAsync(cancellationToken)).Find(request.Id) is { } document
            ? ContentResult<DraftDocument>.Found(document, document.Document.ETag)
            : ContentResult<DraftDocument>.NotFound();
}

/// <summary>The draft as one content pack: every document as saved, and every file of the library by hash.</summary>
public sealed record DraftExport(IReadOnlyList<DraftDocument> Documents, IReadOnlyList<AssetEntry> Assets);

public sealed record ExportDraftQuery : IRequest<ContentResult<DraftExport>>;

public sealed class ExportDraftQueryHandler(IDraftStore drafts) : IRequestHandler<ExportDraftQuery, ContentResult<DraftExport>>
{
    public async Task<ContentResult<DraftExport>> Handle(ExportDraftQuery request, CancellationToken cancellationToken)
    {
        var draft = await drafts.ReadAsync(cancellationToken);
        return ContentResult<DraftExport>.Found(new DraftExport(draft.Documents, draft.Assets), string.Empty);
    }
}
