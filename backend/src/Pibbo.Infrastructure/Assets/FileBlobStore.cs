using System.Text.RegularExpressions;
using Pibbo.Application.Abstractions;

namespace Pibbo.Infrastructure.Assets;

/// <summary>
/// Keeps each file at <c>{BlobsRoot}/{hash[..2]}/{hash}</c>. A file is written beside its place
/// and moved into it, so a reader never opens half a file; a hash already kept is never written
/// again, and nothing here deletes one.
/// </summary>
public sealed partial class FileBlobStore(ContentStoreOptions options) : IBlobStore
{
    public Task<bool> ExistsAsync(string hash, CancellationToken cancellationToken) =>
        Task.FromResult(PathOf(hash) is { } path && File.Exists(path));

    public async Task SaveAsync(string hash, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
    {
        var path = PathOf(hash) ?? throw new ArgumentException("A hash is 64 lowercase hex digits.", nameof(hash));
        if (File.Exists(path))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var beside = $"{path}.{Guid.NewGuid():N}.part";
        try
        {
            await File.WriteAllBytesAsync(beside, bytes, cancellationToken);
            File.Move(beside, path, overwrite: false);
        }
        catch (IOException) when (File.Exists(path))
        {
            // Another writer kept the same bytes first.
        }
        finally
        {
            File.Delete(beside);
        }
    }

    public Task<Stream?> OpenAsync(string hash, CancellationToken cancellationToken)
    {
        if (PathOf(hash) is not { } path)
        {
            return Task.FromResult<Stream?>(null);
        }

        try
        {
            return Task.FromResult<Stream?>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    private string? PathOf(string hash) =>
        Hash().IsMatch(hash) ? Path.Combine(options.BlobsRoot!, hash[..2], hash) : null;

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex Hash();
}
