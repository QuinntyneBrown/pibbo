using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Checking.Rules;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Serving;

/// <summary>
/// Makes a document ready to serve. It walks the body with its kind's fields and puts each
/// embedded entry in place of its key, filled in the same way with the target's fields (its key
/// added under <c>keyAs</c> first, then only the fields it picks); everything else stays as it is.
/// It never goes round in a circle and does a bounded amount of work.
/// </summary>
public sealed class ContentResolver(KindCatalog kinds, RuleLibrary rules)
{
    /// <summary>
    /// The most values one resolution builds; past it, keys are served as they are. The check
    /// refuses a document that would reach it, so checked content is always served whole.
    /// </summary>
    public const int MaxNodes = ContentChecker.MaxServedValues;

    /// <summary>
    /// The document ready to serve, or null when the set holds no such document, its kind is
    /// unknown, or its body is one no check would read (too large, too deep, not valid Unicode).
    /// </summary>
    public ResolvedDocument? Resolve(ContentSet set, string documentId)
    {
        ArgumentNullException.ThrowIfNull(set);
        if (set.Find(documentId) is not { } document
            || kinds.Find(document.Kind) is not { } kind
            || !ContentChecker.IsReadable(document.Body))
        {
            return null;
        }

        var walk = new Walk(new Entries(kinds, set));
        var content = walk.Value(kind.Body, document.Body, document.Id) as JsonObject ?? [];

        var said = new SortedSet<int>();
        var beats = new HashSet<int>();
        foreach (var use in kind.Rules)
        {
            if (rules.Find(use.Rule) is { } rule)
            {
                var context = new RuleContext(set, document, kind, use.Options);
                said.UnionWith(rule.Numbers(context));
                beats.UnionWith(rule.Beats(context));
            }
        }

        var numbers = ImmutableSortedDictionary.CreateBuilder<int, JsonObject>();
        if (NumbersDocument.In(set) is { } numbersDocument)
        {
            foreach (var number in said)
            {
                if (numbersDocument.TryGet(number, out var entry))
                {
                    numbers[number] = (JsonObject)Copy(entry)!;
                    walk.Note(entry, "recording", walk.Recordings);
                    if (beats.Contains(number))
                    {
                        walk.Note(entry, "beat", walk.Recordings);
                    }
                }
            }
        }

        return new ResolvedDocument(
            document.Id,
            document.Kind,
            content,
            Sorted(walk.Pictures),
            Sorted(walk.Recordings),
            numbers.ToImmutable());
    }

    private static string[] Sorted(IEnumerable<string> paths) => paths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    private static JsonNode? Copy(JsonElement value) => JsonNode.Parse(value.GetRawText());

    private sealed class Walk(Entries entries)
    {
        private readonly HashSet<EntryId> _open = [];
        private int _nodes;

        public List<string> Pictures { get; } = [];

        public List<string> Recordings { get; } = [];

        public void Note(JsonElement entry, string name, List<string> into)
        {
            if (entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            {
                into.Add(value.GetString()!);
            }
        }

        /// <summary>A value read with its field, from a document whose own references it resolves against.</summary>
        public JsonNode? Value(Field field, JsonElement value, string documentId)
        {
            if (++_nodes > MaxNodes)
            {
                return Copy(value);
            }

            switch (field)
            {
                case ObjectField obj when value.ValueKind == JsonValueKind.Object:
                    var node = new JsonObject();
                    foreach (var property in value.EnumerateObject())
                    {
                        node[property.Name] = obj.Fields.TryGetValue(property.Name, out var child)
                            ? Value(child, property.Value, documentId)
                            : Copy(property.Value);
                    }

                    return node;
                case ListField list when value.ValueKind == JsonValueKind.Array:
                    var array = new JsonArray();
                    foreach (var item in value.EnumerateArray())
                    {
                        array.Add(Value(list.Of, item, documentId));
                    }

                    return array;
                case MapField map when value.ValueKind == JsonValueKind.Object:
                    var entriesNode = new JsonObject();
                    foreach (var property in value.EnumerateObject())
                    {
                        entriesNode[property.Name] = Value(map.Of, property.Value, documentId);
                    }

                    return entriesNode;
                case RefField { Embed: true } reference:
                    return Embed(reference, value, documentId) ?? Copy(value);
                case PictureField when value.ValueKind == JsonValueKind.String:
                    Pictures.Add(value.GetString()!);
                    return Copy(value);
                case RecordingField when value.ValueKind == JsonValueKind.String:
                    Recordings.Add(value.GetString()!);
                    return Copy(value);
                default:
                    return Copy(value);
            }
        }

        /// <summary>The entry a reference names, filled in; null to serve the key as it is.</summary>
        private JsonNode? Embed(RefField reference, JsonElement value, string documentId)
        {
            if (Entries.KeyOf(value) is not { } key
                || entries.Find(reference, documentId, out _) is not { } target
                || !target.TryGet(key, out var entry))
            {
                return null;
            }

            var id = target.IdOf(key);
            if (_open.Count >= EmbedCycles.MaxDepth || !_open.Add(id))
            {
                return null;
            }

            try
            {
                if (target.EntryField is not ObjectField fields || entry.ValueKind != JsonValueKind.Object)
                {
                    return Value(target.EntryField, entry, target.Document.Id);
                }

                var node = new JsonObject();
                if (reference.KeyAs is { } keyAs)
                {
                    node[keyAs] = Copy(value);
                }

                foreach (var property in entry.EnumerateObject())
                {
                    if ((reference.Pick.Count == 0 || reference.Pick.Contains(property.Name, StringComparer.Ordinal))
                        && property.Name != reference.KeyAs)
                    {
                        node[property.Name] = fields.Fields.TryGetValue(property.Name, out var child)
                            ? Value(child, property.Value, target.Document.Id)
                            : Copy(property.Value);
                    }
                }

                return node;
            }
            finally
            {
                _open.Remove(id);
            }
        }
    }
}
