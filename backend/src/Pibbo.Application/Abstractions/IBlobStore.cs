namespace Pibbo.Application.Abstractions;

/// <summary>
/// Files kept by the hash of their bytes, so a hash always means the same bytes. Nothing replaces
/// or deletes a blob: a release may name it for as long as the store exists.
/// </summary>
public interface IBlobStore
{
    Task<bool> ExistsAsync(string hash, CancellationToken cancellationToken);

    /// <summary>Keeps the bytes under their hash; a hash already kept is left as it is. A reader never sees half a file.</summary>
    Task SaveAsync(string hash, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken);

    /// <summary>The bytes kept under the hash, or null when there are none.</summary>
    Task<Stream?> OpenAsync(string hash, CancellationToken cancellationToken);
}
