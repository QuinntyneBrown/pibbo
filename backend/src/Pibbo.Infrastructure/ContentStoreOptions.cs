using Microsoft.Data.Sqlite;

namespace Pibbo.Infrastructure;

/// <summary>
/// Where content comes from and where files are kept. <see cref="Root"/> holds the reviewed
/// <c>kinds/</c> and <c>pack/</c>; <see cref="AssetsRoot"/> holds the pictures and recordings the
/// pack names, read once to seed an empty store; <see cref="BlobsRoot"/> is where every file is
/// kept by its hash. All three are absolute once <see cref="Resolve"/> has run.
/// </summary>
public sealed class ContentStoreOptions
{
    public const string Section = "Content";

    public string Root { get; set; } = "content";

    /// <summary>Defaults to <c>{Root}/assets</c>.</summary>
    public string? AssetsRoot { get; set; }

    /// <summary>Defaults to a folder <c>blobs</c> beside the database file.</summary>
    public string? BlobsRoot { get; set; }

    public string KindsDirectory => Path.Combine(Root, "kinds");

    public string PackDirectory => Path.Combine(Root, "pack");

    /// <summary>Makes every folder absolute: a relative one is relative to the application, not to where it was started.</summary>
    public ContentStoreOptions Resolve(string applicationRoot, string connectionString)
    {
        var root = Path.GetFullPath(Root, applicationRoot);
        var database = new SqliteConnectionStringBuilder(connectionString).DataSource;
        var beside = string.IsNullOrEmpty(database) || database == ":memory:"
            ? Path.Combine(applicationRoot, "data")
            : Path.GetDirectoryName(Path.GetFullPath(database, applicationRoot)) ?? applicationRoot;
        return new ContentStoreOptions
        {
            Root = root,
            AssetsRoot = Path.GetFullPath(AssetsRoot ?? Path.Combine(root, "assets"), applicationRoot),
            BlobsRoot = Path.GetFullPath(BlobsRoot ?? Path.Combine(beside, "blobs"), applicationRoot),
        };
    }
}
