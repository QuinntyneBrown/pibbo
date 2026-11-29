using MediatR;
using Pibbo.Application.Content.Serving;

namespace Pibbo.Application.Content.Queries;

/// <summary>The index of the release now served.</summary>
public sealed record GetManifestQuery : IRequest<ContentResult<ServedManifest>>;

public sealed class GetManifestQueryHandler(IPublishedContent published)
    : IRequestHandler<GetManifestQuery, ContentResult<ServedManifest>>
{
    public async Task<ContentResult<ServedManifest>> Handle(GetManifestQuery request, CancellationToken cancellationToken) =>
        await published.CurrentAsync(cancellationToken) is { } content
            ? ContentResult<ServedManifest>.Found(content.Manifest, content.Manifest.ETag)
            : ContentResult<ServedManifest>.Unavailable();
}
