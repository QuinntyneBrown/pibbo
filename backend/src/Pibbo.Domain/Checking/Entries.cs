using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking;

/// <summary>
/// Finds the entries references point at: the map or list at a path of a document, indexed by key
/// once for the life of one check or resolution.
/// </summary>
internal sealed class Entries(KindCatalog kinds, ContentSet set)
{
    private readonly Dictionary<(string Document, string Path, string? By), EntryContainer?> _containers = [];

    public ContentSet Set => set;

    public KindCatalog Kinds => kinds;

    /// <summary>The container a reference made from a document points at, or null; says when its document is not there.</summary>
    public EntryContainer? Find(RefField reference, string fromDocument, out bool documentMissing) =>
        Find(reference.Document ?? fromDocument, reference.Path, reference.By, out documentMissing);

    public EntryContainer? Find(string documentId, string path, string? by, out bool documentMissing)
    {
        var document = set.Find(documentId);
        documentMissing = document is null;
        if (document is null)
        {
            return null;
        }

        if (_containers.TryGetValue((documentId, path, by), out var found))
        {
            return found;
        }

        var container = Build(document, path, by);
        _containers[(documentId, path, by)] = container;
        return container;
    }

    /// <summary>A reference's value as the text of a key: a string as it is, a whole number (not <c>-0</c>) in decimal digits; otherwise null.</summary>
    public static string? KeyOf(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number when !JsonWhole.IsMinusZero(value) && JsonWhole.TryRead(value, out var number) => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => null,
    };

    private EntryContainer? Build(ContentDocument document, string path, string? by)
    {
        if (kinds.Find(document.Kind) is not { } kind)
        {
            return null;
        }

        var field = kind.FieldAt(path);
        var isList = field is ListField { Of: ObjectField } && by is not null;
        if (field is not MapField && !isList)
        {
            return null;
        }

        var value = document.Body;
        foreach (var name in path.Split('.'))
        {
            if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out value))
            {
                value = default;
                break;
            }
        }

        var entries = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        var keys = new List<string>();
        var repeated = new HashSet<string>(StringComparer.Ordinal);
        if (field is MapField && value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
            {
                if (entries.TryAdd(property.Name, property.Value))
                {
                    keys.Add(property.Name);
                }
            }
        }
        else if (isList && value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object
                    && item.TryGetProperty(by!, out var key)
                    && KeyOf(key) is { } text)
                {
                    if (entries.TryAdd(text, item))
                    {
                        keys.Add(text);
                    }
                    else
                    {
                        repeated.Add(text);
                    }
                }
            }
        }

        return new EntryContainer(document, path, by, field!, entries, keys, repeated);
    }
}

/// <summary>A map, or a list keyed by one item field, that references point into.</summary>
internal sealed class EntryContainer(
    ContentDocument document,
    string path,
    string? by,
    Field field,
    IReadOnlyDictionary<string, JsonElement> entries,
    IReadOnlyList<string> keys,
    IReadOnlySet<string> repeated)
{
    public ContentDocument Document { get; } = document;

    public string Path { get; } = path;

    public string? By { get; } = by;

    public Field Field { get; } = field;

    /// <summary>The field each key must pass: a map's keys, or a list item's field named by <see cref="By"/>.</summary>
    public Field? KeyField => Field switch
    {
        MapField map => map.Keys,
        ListField { Of: ObjectField item } when By is not null => item.Fields.GetValueOrDefault(By),
        _ => null,
    };

    /// <summary>Whether more than one item of a list has this key, so a reference to it names no one entry.</summary>
    public bool IsRepeated(string key) => repeated.Contains(key);

    /// <summary>The field of each entry: a map's values or a list's items.</summary>
    public Field EntryField => Field is MapField map ? map.Of : ((ListField)Field).Of;

    /// <summary>The keys, in the order the document holds them.</summary>
    public IReadOnlyList<string> Keys { get; } = keys;

    public bool TryGet(string key, out JsonElement entry) => entries.TryGetValue(key, out entry);

    public EntryId IdOf(string key) => new(Document.Id, By is null ? Path : $"{Path}|{By}", key);
}

/// <summary>Which entry: the document, the path of its container and its key.</summary>
internal readonly record struct EntryId(string Document, string Container, string Key);
