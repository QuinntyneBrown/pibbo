using Pibbo.Application.Abstractions;

namespace Pibbo.Api.Contracts;

/// <summary>A file kept in the asset library.</summary>
public sealed record UploadedAssetResponse
{
    /// <summary>The path documents name it by.</summary>
    public required string Path { get; init; }

    /// <summary>SHA-256 of the bytes kept, in hex.</summary>
    public required string Hash { get; init; }

    /// <summary>The content type its bytes were found to be.</summary>
    public required string Type { get; init; }

    /// <summary>Size in bytes.</summary>
    public required long Size { get; init; }

    public static UploadedAssetResponse From(AssetEntry asset) => new() { Path = asset.Path, Hash = asset.Hash, Type = asset.ContentType, Size = asset.Size };
}

/// <summary>One reason content does not pass the check.</summary>
public sealed record ProblemResponse
{
    /// <summary>The id of the document it is in.</summary>
    public required string Document { get; init; }

    /// <summary>Where in the body: field names joined by dots, with [n] for an item of a list. Empty for the document itself.</summary>
    public required string Path { get; init; }

    /// <summary>A stable, kebab-case code an editor branches on.</summary>
    public required string Code { get; init; }

    /// <summary>For a person. It never repeats what was sent.</summary>
    public required string Message { get; init; }

    public static ProblemResponse From(Pibbo.Domain.Documents.ContentProblem problem) =>
        new() { Document = problem.Document, Path = problem.Path, Code = problem.Code, Message = problem.Message };
}

/// <summary>The kinds, from which an editor's form is drawn.</summary>
public sealed record KindsResponse
{
    /// <summary>The definitions every kind may use by name. Each matches the kind language of backend/content/README.md.</summary>
    public required System.Text.Json.JsonElement Definitions { get; init; }

    /// <summary>Every kind's file, by name, with the shared definitions it uses merged in. Each matches the kind language.</summary>
    public required IReadOnlyList<System.Text.Json.JsonElement> Kinds { get; init; }
}

/// <summary>A document of the draft as listed.</summary>
public sealed record DraftDocumentSummaryResponse
{
    public required string Id { get; init; }

    public required string Kind { get; init; }

    public required string ETag { get; init; }

    /// <summary>Who saved it last: the subject of their token, or content-pack.</summary>
    public required string SavedBy { get; init; }

    public required DateTimeOffset SavedAt { get; init; }

    /// <summary>True when the release served holds no such document, or holds another.</summary>
    public required bool Changed { get; init; }
}

/// <summary>The draft against the release served.</summary>
public sealed record DraftDocumentsResponse
{
    public required IReadOnlyList<DraftDocumentSummaryResponse> Documents { get; init; }

    /// <summary>The ids of documents the release served holds and the draft no longer does.</summary>
    public required IReadOnlyList<string> Removed { get; init; }

    public static DraftDocumentsResponse From(Pibbo.Application.Administration.DraftListing listing) => new()
    {
        Documents = [.. listing.Documents.Select(document => new DraftDocumentSummaryResponse
        {
            Id = document.Id,
            Kind = document.Kind,
            ETag = document.ETag,
            SavedBy = document.SavedBy,
            SavedAt = document.SavedAt,
            Changed = document.Changed,
        })],
        Removed = listing.Removed,
    };
}

/// <summary>A document of the draft, with its body as saved.</summary>
public sealed record DraftDocumentResponse
{
    public required string Id { get; init; }

    public required string Kind { get; init; }

    /// <summary>The document's body as saved. Matches the kind's definition.</summary>
    public required System.Text.Json.JsonElement Body { get; init; }

    /// <summary>Send it back as If-Match to change the document.</summary>
    public required string ETag { get; init; }

    public required string SavedBy { get; init; }

    public required DateTimeOffset SavedAt { get; init; }

    public static DraftDocumentResponse From(DraftDocument document) => new()
    {
        Id = document.Document.Id,
        Kind = document.Document.Kind,
        Body = document.Document.Body,
        ETag = document.Document.ETag,
        SavedBy = document.SavedBy,
        SavedAt = document.SavedAt,
    };
}

/// <summary>A document as saved into the draft.</summary>
public sealed record SavedDocumentResponse
{
    public required string Id { get; init; }

    public required string Kind { get; init; }

    public required string ETag { get; init; }

    public required string SavedBy { get; init; }

    public required DateTimeOffset SavedAt { get; init; }

    public static SavedDocumentResponse From(DraftDocument document) => new()
    {
        Id = document.Document.Id,
        Kind = document.Document.Kind,
        ETag = document.Document.ETag,
        SavedBy = document.SavedBy,
        SavedAt = document.SavedAt,
    };
}

/// <summary>A document to save: its kind and its body.</summary>
public sealed record SaveDocumentRequest
{
    public string? Kind { get; init; }

    /// <summary>The document's body. Matches the kind's definition.</summary>
    public System.Text.Json.JsonElement Body { get; init; }
}

/// <summary>A document to save as part of a change.</summary>
public sealed record ChangeSaveRequest
{
    public string? Id { get; init; }

    public string? Kind { get; init; }

    /// <summary>The document's body. Matches the kind's definition.</summary>
    public System.Text.Json.JsonElement Body { get; init; }

    /// <summary>The ETag the document was read with, or "*". A document that exists needs one unless replaceAll is true; given, it must still be current.</summary>
    public string? IfMatch { get; init; }
}

/// <summary>A document to remove as part of a change.</summary>
public sealed record ChangeRemoveRequest
{
    public string? Id { get; init; }

    /// <summary>The ETag the document was read with, or "*". A document that exists needs one unless replaceAll is true; given, it must still be current.</summary>
    public string? IfMatch { get; init; }
}

/// <summary>Several documents to save and remove together: all of them or none.</summary>
public sealed record ChangeRequest
{
    public IReadOnlyList<ChangeSaveRequest>? Save { get; init; }

    public IReadOnlyList<ChangeRemoveRequest>? Remove { get; init; }

    /// <summary>True: the documents saved become the whole draft, and every other document is removed.</summary>
    public bool? ReplaceAll { get; init; }

    /// <remarks>A null item becomes one with no id, kind or body, so the validator refuses it with 400.</remarks>
    public IReadOnlyList<Pibbo.Application.Administration.SaveItem> SaveItems() =>
        [.. (Save ?? []).Select(item => new Pibbo.Application.Administration.SaveItem(item?.Id ?? string.Empty, item?.Kind, item?.Body ?? default, item?.IfMatch))];

    /// <remarks>A null item becomes one with no id, so the validator refuses it with 400.</remarks>
    public IReadOnlyList<Pibbo.Application.Administration.RemoveItem> RemoveItems() =>
        [.. (Remove ?? []).Select(item => new Pibbo.Application.Administration.RemoveItem(item?.Id ?? string.Empty, item?.IfMatch))];
}

/// <summary>A document saved by a change, with its new ETag.</summary>
public sealed record ChangedDocumentResponse
{
    public required string Id { get; init; }

    public required string Kind { get; init; }

    public required string ETag { get; init; }
}

/// <summary>What a change did.</summary>
public sealed record ChangeResponse
{
    public required IReadOnlyList<ChangedDocumentResponse> Saved { get; init; }

    public required IReadOnlyList<string> Removed { get; init; }

    public static ChangeResponse From(Pibbo.Application.Administration.AppliedChange change) => new()
    {
        Saved = [.. change.Saved.Select(document => new ChangedDocumentResponse { Id = document.Id, Kind = document.Kind, ETag = document.ETag })],
        Removed = change.Removed,
    };
}

/// <summary>What a dry run of a change found.</summary>
public sealed record CheckResponse
{
    /// <summary>True when the draft the change would leave passes every check.</summary>
    public required bool Passes { get; init; }

    public required IReadOnlyList<ProblemResponse> Problems { get; init; }

    public static CheckResponse From(Pibbo.Application.Administration.CheckReport report) =>
        new() { Passes = report.Passes, Problems = [.. report.Problems.Select(ProblemResponse.From)] };
}

/// <summary>A document of a content pack: as the reviewed pack holds it, and as a change accepts it.</summary>
public sealed record PackDocumentResponse
{
    public required string Id { get; init; }

    public required string Kind { get; init; }

    /// <summary>The document's body as saved, with no reference filled in. Matches the kind's definition.</summary>
    public required System.Text.Json.JsonElement Body { get; init; }
}

/// <summary>The draft as one content pack, and the files the library shall hold before it is applied elsewhere.</summary>
public sealed record ExportResponse
{
    public required IReadOnlyList<PackDocumentResponse> Documents { get; init; }

    public required IReadOnlyList<AssetSummaryResponse> Assets { get; init; }

    public static ExportResponse From(Pibbo.Application.Administration.DraftExport export) => new()
    {
        Documents = [.. export.Documents.Select(document => new PackDocumentResponse { Id = document.Document.Id, Kind = document.Document.Kind, Body = document.Document.Body })],
        Assets = [.. export.Assets.Select(asset => new AssetSummaryResponse { Path = asset.Path, Hash = asset.Hash, Size = asset.Size, Type = asset.ContentType })],
    };
}

/// <summary>A file of the asset library.</summary>
public sealed record LibraryAssetResponse
{
    public required string Path { get; init; }

    public required string Type { get; init; }

    public required long Size { get; init; }

    public required string Hash { get; init; }

    public required string UploadedBy { get; init; }

    public required DateTimeOffset UploadedAt { get; init; }

    /// <summary>The ids of the draft documents that name it.</summary>
    public required IReadOnlyList<string> UsedBy { get; init; }
}

/// <summary>One page of the asset library.</summary>
public sealed record LibraryResponse
{
    public required IReadOnlyList<LibraryAssetResponse> Assets { get; init; }

    /// <summary>The path to send as after for the next page; absent on the last.</summary>
    public string? Next { get; init; }

    public static LibraryResponse From(Pibbo.Application.Assets.LibraryPage page) => new()
    {
        Assets = [.. page.Assets.Select(item => new LibraryAssetResponse
        {
            Path = item.Asset.Path,
            Type = item.Asset.ContentType,
            Size = item.Asset.Size,
            Hash = item.Asset.Hash,
            UploadedBy = item.Asset.UploadedBy,
            UploadedAt = item.Asset.UploadedAt,
            UsedBy = item.UsedBy,
        })],
        Next = page.Next,
    };
}

/// <summary>A release without its content.</summary>
public sealed record ReleaseSummaryResponse
{
    public required int Number { get; init; }

    /// <summary>The ETag of the manifest while it is served.</summary>
    public required string ETag { get; init; }

    public required string PublishedBy { get; init; }

    public required DateTimeOffset PublishedAt { get; init; }

    public required string Note { get; init; }

    /// <summary>How many documents it holds.</summary>
    public required int Documents { get; init; }

    /// <summary>How many pictures and recordings it holds.</summary>
    public required int Assets { get; init; }

    public static ReleaseSummaryResponse From(ReleaseSummary release) => new()
    {
        Number = release.Number,
        ETag = release.ETag,
        PublishedBy = release.PublishedBy,
        PublishedAt = release.PublishedAt,
        Note = release.Note,
        Documents = release.Documents,
        Assets = release.Assets,
    };
}

/// <summary>One page of releases, newest first.</summary>
public sealed record ReleasesResponse
{
    public required IReadOnlyList<ReleaseSummaryResponse> Releases { get; init; }

    /// <summary>The number to send as before for the next page; absent on the last.</summary>
    public int? Next { get; init; }

    public static ReleasesResponse From(Pibbo.Application.Releases.ReleasePage page) =>
        new() { Releases = [.. page.Releases.Select(ReleaseSummaryResponse.From)], Next = page.Next };
}

/// <summary>A release: who published it, when and why, its documents and its files.</summary>
public sealed record ReleaseResponse
{
    public required int Number { get; init; }

    public required string ETag { get; init; }

    public required string PublishedBy { get; init; }

    public required DateTimeOffset PublishedAt { get; init; }

    public required string Note { get; init; }

    public required IReadOnlyList<ChangedDocumentResponse> Documents { get; init; }

    public required IReadOnlyList<AssetSummaryResponse> Assets { get; init; }

    public static ReleaseResponse From(Release release) => new()
    {
        Number = release.Summary.Number,
        ETag = release.Summary.ETag,
        PublishedBy = release.Summary.PublishedBy,
        PublishedAt = release.Summary.PublishedAt,
        Note = release.Summary.Note,
        Documents = [.. release.Documents.Select(document => new ChangedDocumentResponse { Id = document.Id, Kind = document.Kind, ETag = document.ETag })],
        Assets = [.. release.Assets.Select(asset => new AssetSummaryResponse { Path = asset.Path, Hash = asset.Hash, Size = asset.Size, Type = asset.ContentType })],
    };
}

/// <summary>A release to publish.</summary>
public sealed record PublishRequest
{
    /// <summary>Why: at most 200 characters of the text allow-list. May be empty.</summary>
    public string? Note { get; init; }
}

/// <summary>What the draft holds once a release is restored into it.</summary>
public sealed record RestoreResponse
{
    public required int Documents { get; init; }

    public required int Assets { get; init; }
}
