using Pibbo.Application.Abstractions;
using Pibbo.Domain.Assets;

namespace Pibbo.Infrastructure.Seeding;

/// <summary>The pictures and recordings that seed an empty store, under <c>{AssetsRoot}/pictures</c> and <c>{AssetsRoot}/recordings</c>.</summary>
public sealed class PackFiles(ContentStoreOptions options) : IPackFiles
{
    public async Task<byte[]?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        // A well-formed path never leaves its folder; it is checked again here all the same.
        if (!AssetPath.IsWellFormed(path))
        {
            return null;
        }

        var root = Path.GetFullPath(options.AssetsRoot!);
        var file = Path.GetFullPath(Path.Combine(root, path.TrimStart('/')));
        if (!file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !File.Exists(file))
        {
            return null;
        }

        return await File.ReadAllBytesAsync(file, cancellationToken);
    }
}
