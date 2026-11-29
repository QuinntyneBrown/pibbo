using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Content.Serving;
using Pibbo.Domain.Assets;

namespace Pibbo.Application.Content.Queries;

/// <summary>
/// The bytes the release now served holds at a picture or recording path. A file uploaded and not
/// published is not public: only what the release names is found.
/// </summary>
public sealed record GetAssetQuery(string Path) : IRequest<ContentResult<ServedFile>>;

/// <summary>A file to send: what it is, and its bytes, which the receiver disposes of.</summary>
public sealed record ServedFile(ServedAsset Asset, Stream Content);

public sealed class GetAssetQueryHandler(IPublishedContent published, IBlobStore blobs)
    : IRequestHandler<GetAssetQuery, ContentResult<ServedFile>>
{
    public async Task<ContentResult<ServedFile>> Handle(GetAssetQuery request, CancellationToken cancellationToken)
    {
        // A path that is not well formed is simply not held: no lookup is needed to know it.
        if (!AssetPath.IsWellFormed(request.Path))
        {
            return ContentResult<ServedFile>.NotFound();
        }

        if (await published.CurrentAsync(cancellationToken) is not { } content)
        {
            return ContentResult<ServedFile>.Unavailable();
        }

        return await ServedFiles.OpenAsync(blobs, content.Asset(request.Path), cancellationToken);
    }
}

public static class ServedFiles
{
    public static async Task<ContentResult<ServedFile>> OpenAsync(IBlobStore blobs, ServedAsset? asset, CancellationToken cancellationToken)
    {
        if (asset is null || await blobs.OpenAsync(asset.Hash, cancellationToken) is not { } stream)
        {
            return ContentResult<ServedFile>.NotFound();
        }

        return ContentResult<ServedFile>.Found(new ServedFile(asset, stream), $"\"{asset.Hash}\"");
    }
}
