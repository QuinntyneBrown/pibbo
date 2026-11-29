using System.Text;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Content;
using Pibbo.Domain.Documents;

namespace Pibbo.Application.Releases;

/// <summary>How a release is made from documents and the library entries of the files they name.</summary>
public static class Releases
{
    public static Release Build(
        int number,
        IEnumerable<ContentDocument> documents,
        IEnumerable<AssetEntry> assets,
        string publishedBy,
        DateTimeOffset publishedAt,
        string note)
    {
        var held = documents.OrderBy(document => document.Id, StringComparer.Ordinal).ToArray();
        var files = assets
            .Select(asset => new ReleaseAsset(asset.Path, asset.Hash, asset.ContentType, asset.Size))
            .OrderBy(asset => asset.Path, StringComparer.Ordinal)
            .ToArray();
        var summary = new ReleaseSummary(number, TagOf(number, held, files), publishedBy, publishedAt, note, held.Length, files.Length);
        return new Release(summary, held, files);
    }

    /// <summary>
    /// The release's ETag, which tags its manifest: a hash of its number, each document's id and
    /// ETag and each file's path and hash. The number is in it, so two releases never share one.
    /// </summary>
    public static string TagOf(int number, IEnumerable<ContentDocument> documents, IEnumerable<ReleaseAsset> assets)
    {
        var text = new StringBuilder().Append("release ").Append(number).Append('\n');
        foreach (var document in documents)
        {
            text.Append("document ").Append(document.Id).Append(' ').Append(document.ETag).Append('\n');
        }

        foreach (var asset in assets)
        {
            text.Append("asset ").Append(asset.Path).Append(' ').Append(asset.Hash).Append('\n');
        }

        return ContentHash.TagOfText(text.ToString());
    }
}
