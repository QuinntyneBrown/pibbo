using System.Text.Json;

namespace Pibbo.Application.Content.Serving;

/// <summary>A picture or recording as a release (or the draft) holds it.</summary>
public sealed record ServedAsset(string Path, string Hash, long Size, string Type);

/// <summary>A number a document can say: its word, its recording, and the dance's beat when there is one.</summary>
public sealed record SpokenNumber(string Word, string Recording, string? Beat);

/// <summary>
/// A document ready to serve: its content with every embedded reference filled in, the numbers it
/// says, and every picture and recording it names. <see cref="Content"/> is an immutable JSON value,
/// so one instance is safely served to many requests at once.
/// </summary>
public sealed record ServedDocument(
    string Id,
    string Kind,
    JsonElement Content,
    IReadOnlyDictionary<int, SpokenNumber> Numbers,
    IReadOnlyList<string> Pictures,
    IReadOnlyList<string> Recordings,
    string ETag);

/// <summary>An activity's entry in the catalogue: how Home shows it. Every part is absent when the catalogue does not list it.</summary>
public sealed record CatalogueEntry(string? Group, string? Name, string? Glyph, string? Recording, string? Path)
{
    public static CatalogueEntry None { get; } = new(null, null, null, null, null);
}

/// <summary>An activity ready to serve: its document and its catalogue entry, with an ETag of the two together.</summary>
public sealed record ServedActivity(ServedDocument Document, CatalogueEntry Entry, string ETag);

/// <summary>A lesson as the <c>lessons</c> document holds it.</summary>
public sealed record ServedLesson(string Id, string Kicker, string Title, string Recording, IReadOnlyList<string> Activities, string ETag);

public sealed record ManifestActivity(string Id, string Kind, string? Group, string? Name, string ETag);

public sealed record ManifestLesson(string Id, string Title);

public sealed record ManifestDocument(string Id, string Kind, string ETag);

/// <summary>The index of what is served: every document and file with its tag.</summary>
public sealed record ServedManifest(
    string ContentVersion,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<ManifestActivity> Activities,
    IReadOnlyList<ManifestLesson> Lessons,
    IReadOnlyList<ManifestDocument> Documents,
    IReadOnlyList<ServedAsset> Assets,
    string ETag);

/// <summary>Everything one release (or the draft) serves, resolved once and looked up by id or path.</summary>
public sealed class ServedContent(
    ServedManifest manifest,
    IReadOnlyDictionary<string, ServedDocument> documents,
    IReadOnlyDictionary<string, ServedActivity> activities,
    IReadOnlyDictionary<string, ServedLesson> lessons,
    IReadOnlyDictionary<string, ServedAsset> assets)
{
    public ServedManifest Manifest { get; } = manifest;

    public ServedDocument? Document(string id) => documents.GetValueOrDefault(id);

    public ServedActivity? Activity(string id) => activities.GetValueOrDefault(id);

    public ServedLesson? Lesson(string id) => lessons.GetValueOrDefault(id);

    public ServedAsset? Asset(string path) => assets.GetValueOrDefault(path);
}
