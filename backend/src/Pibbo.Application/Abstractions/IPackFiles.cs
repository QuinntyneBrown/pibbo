namespace Pibbo.Application.Abstractions;

/// <summary>The pictures and recordings that ship with the reviewed content pack, read when an empty store is seeded.</summary>
public interface IPackFiles
{
    /// <summary>The bytes of the file at an asset path, or null when there is none.</summary>
    Task<byte[]?> ReadAsync(string path, CancellationToken cancellationToken);
}
