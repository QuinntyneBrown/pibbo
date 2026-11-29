namespace Pibbo.Infrastructure.Persistence;

/// <summary>The draft's one version token: every write compares it and raises it by one.</summary>
public sealed class DraftStateRow
{
    public const int OnlyId = 1;

    public int Id { get; set; }

    public long Version { get; set; }
}

/// <summary>A document of the draft. <see cref="Body"/> is JSON as it was sent, read only through its kind.</summary>
public sealed class DraftDocumentRow
{
    public required string Id { get; set; }

    public required string Kind { get; set; }

    public required string Body { get; set; }

    public required string ETag { get; set; }

    /// <summary>The staff member's id from their token, or the content pack. Never anything about a child.</summary>
    public required string SavedBy { get; set; }

    public DateTimeOffset SavedAt { get; set; }
}

/// <summary>A path in the asset library and the hash of the newest file uploaded to it.</summary>
public sealed class AssetRow
{
    public required string Path { get; set; }

    public required string Hash { get; set; }

    public required string ContentType { get; set; }

    public long Size { get; set; }

    public required string UploadedBy { get; set; }

    public DateTimeOffset UploadedAt { get; set; }
}

/// <summary>One release. Releases are only ever added; the highest number is served.</summary>
public sealed class ReleaseRow
{
    public int Number { get; set; }

    public required string ETag { get; set; }

    public required string PublishedBy { get; set; }

    public DateTimeOffset PublishedAt { get; set; }

    public required string Note { get; set; }
}

/// <summary>A document as a release holds it: copied, never pointing back at the draft.</summary>
public sealed class ReleaseDocumentRow
{
    public int ReleaseNumber { get; set; }

    public required string DocumentId { get; set; }

    public required string Kind { get; set; }

    public required string Body { get; set; }

    public required string ETag { get; set; }
}

/// <summary>A file a release holds, by the hash it was published with.</summary>
public sealed class ReleaseAssetRow
{
    public int ReleaseNumber { get; set; }

    public required string Path { get; set; }

    public required string Hash { get; set; }

    public required string ContentType { get; set; }

    public long Size { get; set; }
}
