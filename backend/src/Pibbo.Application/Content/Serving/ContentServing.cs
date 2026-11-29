using System.Text.Json;
using System.Text.Json.Nodes;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Serving;

namespace Pibbo.Application.Content.Serving;

/// <summary>
/// Makes a set of documents ready to serve, once: each document resolved, each activity with its
/// catalogue entry, each lesson, and the manifest. Every answer's ETag is a hash of its own
/// representation, so a document that did not change keeps its ETag across releases.
/// </summary>
public static class ContentServing
{
    public const string CatalogueId = "catalogue";
    public const string LessonsId = "lessons";

    /// <param name="manifestETag">The manifest's ETag (a release's own), or null to tag the manifest by its representation.</param>
    public static ServedContent Build(
        CheckedKinds kinds,
        ContentSet set,
        IEnumerable<ServedAsset> assets,
        string contentVersion,
        DateTimeOffset? publishedAt,
        string? manifestETag)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(set);

        var documents = new Dictionary<string, ServedDocument>(StringComparer.Ordinal);
        foreach (var id in set.Documents.Keys)
        {
            if (kinds.Resolver.Resolve(set, id) is { } resolved)
            {
                documents[id] = Serve(resolved);
            }
        }

        var catalogue = CatalogueEntries(set.Find(CatalogueId));
        var activities = new Dictionary<string, ServedActivity>(StringComparer.Ordinal);
        foreach (var document in documents.Values)
        {
            if (kinds.Catalog.Find(document.Kind) is { IsActivity: true })
            {
                var entry = catalogue.GetValueOrDefault(document.Id) ?? CatalogueEntry.None;
                activities[document.Id] = new ServedActivity(document, entry, ContentHash.TagOf(ActivityRepresentation(document, entry)));
            }
        }

        var lessons = Lessons(set.Find(LessonsId));
        var served = assets.OrderBy(asset => asset.Path, StringComparer.Ordinal).ToArray();
        var manifest = Manifest(contentVersion, publishedAt, catalogue, activities, lessons, documents, served, manifestETag);
        return new ServedContent(
            manifest,
            documents,
            activities,
            lessons.ToDictionary(lesson => lesson.Id, StringComparer.Ordinal),
            served.ToDictionary(asset => asset.Path, StringComparer.Ordinal));
    }

    private static ServedDocument Serve(ResolvedDocument resolved)
    {
        // A beat is served only when the resolver listed it (its rule asks for beats), so every
        // path the answer names is among the recordings a client fetches first.
        var listed = resolved.Recordings.ToHashSet(StringComparer.Ordinal);
        var numbers = resolved.Numbers.ToDictionary(
            pair => pair.Key,
            pair => new SpokenNumber(
                TextOf(pair.Value, "word") ?? string.Empty,
                TextOf(pair.Value, "recording") ?? string.Empty,
                TextOf(pair.Value, "beat") is { } beat && listed.Contains(beat) ? beat : null));
        var content = JsonSerializer.SerializeToElement(resolved.Content);
        var representation = DocumentRepresentation(resolved.Id, resolved.Kind, content, numbers, resolved.Pictures, resolved.Recordings);
        return new ServedDocument(
            resolved.Id,
            resolved.Kind,
            content,
            numbers,
            resolved.Pictures,
            resolved.Recordings,
            ContentHash.TagOf(representation));
    }

    private static JsonObject DocumentRepresentation(
        string id,
        string kind,
        JsonElement content,
        IReadOnlyDictionary<int, SpokenNumber> numbers,
        IReadOnlyList<string> pictures,
        IReadOnlyList<string> recordings)
    {
        var representation = new JsonObject
        {
            ["id"] = id,
            ["kind"] = kind,
            ["content"] = JsonSerializer.SerializeToNode(content),
            ["pictures"] = new JsonArray([.. pictures.Select(path => (JsonNode?)path)]),
            ["recordings"] = new JsonArray([.. recordings.Select(path => (JsonNode?)path)]),
        };
        if (numbers.Count > 0)
        {
            var said = new JsonObject();
            foreach (var (number, spoken) in numbers.OrderBy(pair => pair.Key))
            {
                var entry = new JsonObject { ["word"] = spoken.Word, ["recording"] = spoken.Recording };
                if (spoken.Beat is not null)
                {
                    entry["beat"] = spoken.Beat;
                }

                said[number.ToString(System.Globalization.CultureInfo.InvariantCulture)] = entry;
            }

            representation["numbers"] = said;
        }

        return representation;
    }

    private static JsonObject ActivityRepresentation(ServedDocument document, CatalogueEntry entry)
    {
        var representation = DocumentRepresentation(document.Id, document.Kind, document.Content, document.Numbers, document.Pictures, document.Recordings);
        foreach (var (name, value) in new[] { ("group", entry.Group), ("name", entry.Name), ("glyph", entry.Glyph), ("recording", entry.Recording), ("path", entry.Path) })
        {
            if (value is not null)
            {
                representation[name] = value;
            }
        }

        return representation;
    }

    /// <summary>The catalogue's activities by id, in the catalogue's order.</summary>
    private static Dictionary<string, CatalogueEntry> CatalogueEntries(ContentDocument? catalogue)
    {
        var entries = new Dictionary<string, CatalogueEntry>(StringComparer.Ordinal);
        foreach (var item in Items(catalogue, "activities"))
        {
            if (TextOf(item, "id") is { } id && !entries.ContainsKey(id))
            {
                entries[id] = new CatalogueEntry(TextOf(item, "group"), TextOf(item, "name"), TextOf(item, "glyph"), TextOf(item, "recording"), TextOf(item, "path"));
            }
        }

        return entries;
    }

    private static List<ServedLesson> Lessons(ContentDocument? lessons)
    {
        var served = new List<ServedLesson>();
        foreach (var item in Items(lessons, "lessons"))
        {
            if (TextOf(item, "id") is not { } id || served.Exists(lesson => lesson.Id == id))
            {
                continue;
            }

            var activities = item.TryGetProperty("activities", out var list) && list.ValueKind == JsonValueKind.Array
                ? list.EnumerateArray().Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString()!).ToArray()
                : [];
            var kicker = TextOf(item, "kicker") ?? string.Empty;
            var title = TextOf(item, "title") ?? string.Empty;
            var recording = TextOf(item, "recording") ?? string.Empty;
            var representation = new JsonObject
            {
                ["id"] = id,
                ["kicker"] = kicker,
                ["title"] = title,
                ["recording"] = recording,
                ["activities"] = new JsonArray([.. activities.Select(activity => (JsonNode?)activity)]),
            };
            served.Add(new ServedLesson(id, kicker, title, recording, activities, ContentHash.TagOf(representation)));
        }

        return served;
    }

    private static ServedManifest Manifest(
        string contentVersion,
        DateTimeOffset? publishedAt,
        Dictionary<string, CatalogueEntry> catalogue,
        Dictionary<string, ServedActivity> activities,
        List<ServedLesson> lessons,
        Dictionary<string, ServedDocument> documents,
        ServedAsset[] assets,
        string? manifestETag)
    {
        // The catalogue's order first; an activity the catalogue does not list follows, by id.
        var listed = catalogue.Keys.Where(activities.ContainsKey)
            .Concat(activities.Keys.Where(id => !catalogue.ContainsKey(id)).Order(StringComparer.Ordinal))
            .Select(id => activities[id])
            .Select(activity => new ManifestActivity(activity.Document.Id, activity.Document.Kind, activity.Entry.Group, activity.Entry.Name, activity.ETag))
            .ToArray();
        var manifestLessons = lessons.Select(lesson => new ManifestLesson(lesson.Id, lesson.Title)).ToArray();
        var manifestDocuments = documents.Values
            .OrderBy(document => document.Id, StringComparer.Ordinal)
            .Select(document => new ManifestDocument(document.Id, document.Kind, document.ETag))
            .ToArray();
        var eTag = manifestETag ?? ContentHash.TagOf(JsonSerializer.SerializeToNode(new
        {
            contentVersion,
            publishedAt,
            activities = listed,
            lessons = manifestLessons,
            documents = manifestDocuments,
            assets,
        })!);
        return new ServedManifest(contentVersion, publishedAt, listed, manifestLessons, manifestDocuments, assets, eTag);
    }

    private static IEnumerable<JsonElement> Items(ContentDocument? document, string field) =>
        document is not null
        && document.Body.ValueKind == JsonValueKind.Object
        && document.Body.TryGetProperty(field, out var list)
        && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object)
            : [];

    private static string? TextOf(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? TextOf(JsonObject item, string name) =>
        item.TryGetPropertyValue(name, out var value) && value is JsonValue text && text.TryGetValue<string>(out var read) ? read : null;
}
