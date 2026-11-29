namespace Pibbo.Application.Abstractions;

/// <summary>
/// Makes the content store ready before the first read: its schema built, and an empty store
/// seeded from the reviewed content pack. Cheap once it is ready.
/// </summary>
public interface IContentStoreReadiness
{
    Task EnsureAsync(CancellationToken cancellationToken);
}
