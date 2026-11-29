using Pibbo.Application.Abstractions;
using Pibbo.Application.Content.Serving;

namespace Pibbo.Application.Content;

/// <summary>The newest release, ready to serve. The public queries read through it and nothing else.</summary>
public interface IPublishedContent
{
    /// <summary>
    /// The newest release, or null when there is none (or the kinds cannot be read). It asks the
    /// store for the newest release on every call, so a new release is served at once, on every instance.
    /// </summary>
    Task<ServedContent?> CurrentAsync(CancellationToken cancellationToken);
}

/// <summary>Reads the newest release's number each time and serves it from the cache, built once per number.</summary>
public sealed class PublishedContent(IReleaseStore releases, ContentModel model, ReleaseCache cache) : IPublishedContent
{
    public async Task<ServedContent?> CurrentAsync(CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds || await releases.CurrentAsync(cancellationToken) is not { } current)
        {
            return null;
        }

        return await cache.GetOrBuildAsync(
            current.Number,
            async token => await releases.ReadAsync(current.Number, token) is { } release
                ? ContentServing.Build(
                    kinds,
                    new Domain.Documents.ContentSet(release.Documents, release.Assets.Select(asset => asset.Path)),
                    release.Assets.Select(asset => new ServedAsset(asset.Path, asset.Hash, asset.Size, asset.ContentType)),
                    current.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    release.Summary.PublishedAt,
                    release.Summary.ETag)
                : null,
            cancellationToken);
    }
}

/// <summary>
/// Served releases by number. A release never changes, so what is held under a number is never
/// refreshed. It holds at most <see cref="Capacity"/>: the current release and the one before it,
/// which requests already under way may still read.
/// </summary>
public sealed class ReleaseCache : IDisposable
{
    public const int Capacity = 2;

    private readonly SemaphoreSlim _building = new(1, 1);
    private readonly SortedDictionary<int, ServedContent> _held = [];
    private readonly Lock _lock = new();

    public void Dispose() => _building.Dispose();

    public async Task<ServedContent?> GetOrBuildAsync(
        int number,
        Func<CancellationToken, Task<ServedContent?>> build,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(build);
        if (Held(number) is { } held)
        {
            return held;
        }

        // One release is built at a time, so a burst of first requests builds it once.
        await _building.WaitAsync(cancellationToken);
        try
        {
            if (Held(number) is { } built)
            {
                return built;
            }

            var content = await build(cancellationToken);
            if (content is not null)
            {
                lock (_lock)
                {
                    _held[number] = content;
                    while (_held.Count > Capacity)
                    {
                        _held.Remove(_held.Keys.First());
                    }
                }
            }

            return content;
        }
        finally
        {
            _building.Release();
        }
    }

    private ServedContent? Held(int number)
    {
        lock (_lock)
        {
            return _held.GetValueOrDefault(number);
        }
    }
}
