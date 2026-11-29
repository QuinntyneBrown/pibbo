using Pibbo.Domain.Documents;

namespace Pibbo.Application.Abstractions;

/// <summary>
/// The one draft staff change. A write is applied only to the draft it was planned against, so
/// two changes that arrive together are checked one after the other.
/// </summary>
public interface IDraftStore
{
    Task<Draft> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Writes the change in one go. False when the draft changed since <paramref name="read"/>:
    /// the caller reads it again, checks the change again and retries.
    /// </summary>
    Task<bool> TryWriteAsync(Draft read, DraftChange change, CancellationToken cancellationToken);
}

/// <summary>The draft as read: its version token, its documents and its asset library.</summary>
public sealed record Draft(long Version, IReadOnlyList<DraftDocument> Documents, IReadOnlyList<AssetEntry> Assets)
{
    public static Draft Empty { get; } = new(0, [], []);

    public DraftDocument? Find(string id) => Documents.FirstOrDefault(document => document.Document.Id == id);

    public AssetEntry? Asset(string path) => Assets.FirstOrDefault(asset => asset.Path == path);

    /// <summary>The draft as a set the check reads: its documents and the paths its library holds.</summary>
    public ContentSet ToSet() => new(Documents.Select(document => document.Document), Assets.Select(asset => asset.Path));
}

/// <summary>A document in the draft, with who saved it and when.</summary>
public sealed record DraftDocument(ContentDocument Document, string SavedBy, DateTimeOffset SavedAt);

/// <summary>A path in the asset library: the hash of the newest file uploaded to it, its type and size, who and when.</summary>
public sealed record AssetEntry(string Path, string Hash, string ContentType, long Size, string UploadedBy, DateTimeOffset UploadedAt);

/// <summary>
/// What one write does. With <see cref="ReplaceAllDocuments"/> (or <see cref="ReplaceAllAssets"/>)
/// the documents (or assets) saved become the whole draft (or library).
/// </summary>
public sealed record DraftChange(
    IReadOnlyList<DraftDocument> SaveDocuments,
    IReadOnlyList<string> RemoveDocuments,
    IReadOnlyList<AssetEntry> SaveAssets,
    IReadOnlyList<string> RemoveAssets,
    bool ReplaceAllDocuments = false,
    bool ReplaceAllAssets = false)
{
    public static DraftChange Documents(IReadOnlyList<DraftDocument> save, IReadOnlyList<string> remove, bool replaceAll = false) =>
        new(save, remove, [], [], replaceAll);

    public static DraftChange Assets(IReadOnlyList<AssetEntry> save, IReadOnlyList<string> remove) => new([], [], save, remove);
}
