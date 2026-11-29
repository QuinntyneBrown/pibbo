using System.Collections.Immutable;

namespace Pibbo.Domain.Documents;

/// <summary>
/// Documents by id, and the paths of the pictures and recordings that exist: everything a check
/// or a resolution reads. It never changes; a change makes a new set.
/// </summary>
public sealed class ContentSet
{
    private readonly ImmutableSortedDictionary<string, ContentDocument> _documents;
    private readonly ImmutableSortedSet<string> _assets;

    public ContentSet(IEnumerable<ContentDocument> documents, IEnumerable<string> assets)
        : this(
            ImmutableSortedDictionary<string, ContentDocument>.Empty.WithComparers(StringComparer.Ordinal).SetItems(
                documents.Select(document => KeyValuePair.Create(document.Id, document))),
            ImmutableSortedSet.CreateRange(StringComparer.Ordinal, assets))
    {
    }

    private ContentSet(ImmutableSortedDictionary<string, ContentDocument> documents, ImmutableSortedSet<string> assets)
    {
        _documents = documents;
        _assets = assets;
    }

    public static ContentSet Empty { get; } = new([], []);

    /// <summary>The documents by id, in ordinal order of id.</summary>
    public IReadOnlyDictionary<string, ContentDocument> Documents => _documents;

    /// <summary>The asset paths that exist, in ordinal order.</summary>
    public IReadOnlySet<string> Assets => _assets;

    public ContentDocument? Find(string id) => _documents.GetValueOrDefault(id);

    /// <summary>The set with these documents saved, each replacing any of its id, and these ids removed.</summary>
    public ContentSet With(IEnumerable<ContentDocument> save, IEnumerable<string> remove)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(remove);
        var documents = _documents.RemoveRange(remove)
            .SetItems(save.Select(document => KeyValuePair.Create(document.Id, document)));
        return new ContentSet(documents, _assets);
    }

    /// <summary>The set with these asset paths added and these removed.</summary>
    public ContentSet WithAssets(IEnumerable<string> add, IEnumerable<string> remove)
    {
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(remove);
        return new ContentSet(_documents, _assets.Except(remove).Union(add));
    }
}
