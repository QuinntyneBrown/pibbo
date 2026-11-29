using Pibbo.Domain.Documents;

namespace Pibbo.Application.Abstractions;

/// <summary>
/// The releases. A release is only ever added, never changed: there is no member that updates
/// or removes one. The newest is the one served.
/// </summary>
public interface IReleaseStore
{
    /// <summary>The newest release, or null when there is none or the store cannot be reached. Cheap: asked on every request.</summary>
    Task<ReleaseSummary?> CurrentAsync(CancellationToken cancellationToken);

    Task<Release?> ReadAsync(int number, CancellationToken cancellationToken);

    /// <summary>Up to <paramref name="limit"/> releases numbered below <paramref name="before"/> (all when null), newest first.</summary>
    Task<IReadOnlyList<ReleaseSummary>> ListAsync(int? before, int limit, CancellationToken cancellationToken);

    /// <summary>Adds the release under <paramref name="expectedNumber"/>; null when that number was taken first.</summary>
    Task<ReleaseSummary?> TryAddAsync(int expectedNumber, Release release, CancellationToken cancellationToken);
}

/// <summary>One release without its content. <see cref="Documents"/> and <see cref="Assets"/> are counts.</summary>
public sealed record ReleaseSummary(
    int Number,
    string ETag,
    string PublishedBy,
    DateTimeOffset PublishedAt,
    string Note,
    int Documents,
    int Assets);

/// <summary>One release: every document as it was published, and the hash of every file they name.</summary>
public sealed record Release(ReleaseSummary Summary, IReadOnlyList<ContentDocument> Documents, IReadOnlyList<ReleaseAsset> Assets);

/// <summary>A file a release holds: its path, and the hash of the bytes it was published with.</summary>
public sealed record ReleaseAsset(string Path, string Hash, string ContentType, long Size);
