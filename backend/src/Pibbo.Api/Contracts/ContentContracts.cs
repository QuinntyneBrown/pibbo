using System.Globalization;
using System.Text.Json;
using Pibbo.Application.Content.Serving;

namespace Pibbo.Api.Contracts;

/// <summary>The index of the release now served: every activity, lesson, document and file, each with what tells a client it changed.</summary>
public sealed record ManifestResponse
{
    /// <summary>The release number, as text ("3"); "draft" in a preview.</summary>
    public required string ContentVersion { get; init; }

    /// <summary>When the release was published. Absent in a preview.</summary>
    public DateTimeOffset? PublishedAt { get; init; }

    /// <summary>The activities, in the order Home offers them.</summary>
    public required IReadOnlyList<ManifestActivityResponse> Activities { get; init; }

    /// <summary>The lessons, in order.</summary>
    public required IReadOnlyList<ManifestLessonResponse> Lessons { get; init; }

    /// <summary>Every document, by id.</summary>
    public required IReadOnlyList<ManifestDocumentResponse> Documents { get; init; }

    /// <summary>Every picture and recording, by path.</summary>
    public required IReadOnlyList<AssetSummaryResponse> Assets { get; init; }

    public static ManifestResponse From(ServedManifest manifest) => new()
    {
        ContentVersion = manifest.ContentVersion,
        PublishedAt = manifest.PublishedAt,
        Activities = [.. manifest.Activities.Select(activity => new ManifestActivityResponse
        {
            Id = activity.Id,
            Kind = activity.Kind,
            Group = activity.Group,
            Name = activity.Name,
            ETag = activity.ETag,
        })],
        Lessons = [.. manifest.Lessons.Select(lesson => new ManifestLessonResponse { Id = lesson.Id, Title = lesson.Title })],
        Documents = [.. manifest.Documents.Select(document => new ManifestDocumentResponse { Id = document.Id, Kind = document.Kind, ETag = document.ETag })],
        Assets = [.. manifest.Assets.Select(AssetSummaryResponse.From)],
    };
}

/// <summary>An activity as the manifest lists it.</summary>
public sealed record ManifestActivityResponse
{
    /// <summary>The activity's id: GET /api/v1/activities/{id} returns it.</summary>
    public required string Id { get; init; }

    /// <summary>The activity's kind.</summary>
    public required string Kind { get; init; }

    /// <summary>The id of the group Home shows it in, from the catalogue.</summary>
    public string? Group { get; init; }

    /// <summary>The name, shown and given as the text alternative, from the catalogue.</summary>
    public string? Name { get; init; }

    /// <summary>The ETag GET /api/v1/activities/{id} answers with.</summary>
    public required string ETag { get; init; }
}

/// <summary>A lesson as the manifest lists it.</summary>
public sealed record ManifestLessonResponse
{
    /// <summary>The lesson's id: GET /api/v1/lessons/{id} returns it.</summary>
    public required string Id { get; init; }

    public required string Title { get; init; }
}

/// <summary>A document as the manifest lists it.</summary>
public sealed record ManifestDocumentResponse
{
    /// <summary>The document's id: GET /api/v1/documents/{id} returns it.</summary>
    public required string Id { get; init; }

    public required string Kind { get; init; }

    /// <summary>The ETag GET /api/v1/documents/{id} answers with.</summary>
    public required string ETag { get; init; }
}

/// <summary>A picture or recording: its path, the hash of its bytes (also its ETag), its size and type.</summary>
public sealed record AssetSummaryResponse
{
    public required string Path { get; init; }

    /// <summary>SHA-256 of the bytes, in hex. The file is served with it as its ETag.</summary>
    public required string Hash { get; init; }

    /// <summary>Size in bytes.</summary>
    public required long Size { get; init; }

    /// <summary>The content type.</summary>
    public required string Type { get; init; }

    public static AssetSummaryResponse From(ServedAsset asset) => new() { Path = asset.Path, Hash = asset.Hash, Size = asset.Size, Type = asset.Type };
}

/// <summary>A number a document can say, so no path of a recording is built in code.</summary>
public sealed record SpokenNumberResponse
{
    /// <summary>The number in words.</summary>
    public required string Word { get; init; }

    /// <summary>The path of the recording that says it.</summary>
    public required string Recording { get; init; }

    /// <summary>The path of the recording that says it over one beat of the dance, when there is one.</summary>
    public string? Beat { get; init; }

    public static IReadOnlyDictionary<string, SpokenNumberResponse>? From(IReadOnlyDictionary<int, SpokenNumber> numbers) =>
        numbers.Count == 0
            ? null
            : numbers.OrderBy(pair => pair.Key).ToDictionary(
                pair => pair.Key.ToString(CultureInfo.InvariantCulture),
                pair => new SpokenNumberResponse { Word = pair.Value.Word, Recording = pair.Value.Recording, Beat = pair.Value.Beat });
}

/// <summary>A document: its kind and its content with every embedded reference filled in, and every file it names.</summary>
public sealed record DocumentResponse
{
    public required string Id { get; init; }

    /// <summary>The document's kind, which says what its content holds.</summary>
    public required string Kind { get; init; }

    /// <summary>The document's content. Matches the kind's definition.</summary>
    public required JsonElement Content { get; init; }

    /// <summary>Every number the document can say, by numeral.</summary>
    public IReadOnlyDictionary<string, SpokenNumberResponse>? Numbers { get; init; }

    /// <summary>The paths of the pictures to have ready before its first round.</summary>
    public required IReadOnlyList<string> Pictures { get; init; }

    /// <summary>The paths of the recordings to have ready before its first round.</summary>
    public required IReadOnlyList<string> Recordings { get; init; }

    public static DocumentResponse From(ServedDocument document) => new()
    {
        Id = document.Id,
        Kind = document.Kind,
        Content = document.Content,
        Numbers = SpokenNumberResponse.From(document.Numbers),
        Pictures = document.Pictures,
        Recordings = document.Recordings,
    };
}

/// <summary>An activity: its catalogue entry, its kind and all of its content, and every file it names.</summary>
public sealed record ActivityResponse
{
    public required string Id { get; init; }

    /// <summary>The activity's kind, which says what its content holds and which screen plays it.</summary>
    public required string Kind { get; init; }

    /// <summary>The id of the group Home shows it in.</summary>
    public string? Group { get; init; }

    /// <summary>The name, shown and given as the text alternative.</summary>
    public string? Name { get; init; }

    /// <summary>The short picture-like text drawn on its card.</summary>
    public string? Glyph { get; init; }

    /// <summary>The path of the recording that speaks the name. Home plays it, so the catalogue document lists it, not <c>recordings</c>.</summary>
    public string? Recording { get; init; }

    /// <summary>The screen it opens.</summary>
    public string? Path { get; init; }

    /// <summary>The activity's content: every word, sound, number, line and limit its rounds use. Matches the kind's definition.</summary>
    public required JsonElement Content { get; init; }

    /// <summary>Every number the activity can say, by numeral.</summary>
    public IReadOnlyDictionary<string, SpokenNumberResponse>? Numbers { get; init; }

    /// <summary>The paths of the pictures to have ready before its first round.</summary>
    public required IReadOnlyList<string> Pictures { get; init; }

    /// <summary>The paths of the recordings to have ready before its first round: every recording its content and numbers name.</summary>
    public required IReadOnlyList<string> Recordings { get; init; }

    public static ActivityResponse From(ServedActivity activity) => new()
    {
        Id = activity.Document.Id,
        Kind = activity.Document.Kind,
        Group = activity.Entry.Group,
        Name = activity.Entry.Name,
        Glyph = activity.Entry.Glyph,
        Recording = activity.Entry.Recording,
        Path = activity.Entry.Path,
        Content = activity.Document.Content,
        Numbers = SpokenNumberResponse.From(activity.Document.Numbers),
        Pictures = activity.Document.Pictures,
        Recordings = activity.Document.Recordings,
    };
}

/// <summary>A lesson: the activities a child meets in it, in order.</summary>
public sealed record LessonResponse
{
    public required string Id { get; init; }

    /// <summary>The small line above the title.</summary>
    public required string Kicker { get; init; }

    public required string Title { get; init; }

    /// <summary>The path of the recording that speaks the title.</summary>
    public required string Recording { get; init; }

    /// <summary>The ids of its activities, in order.</summary>
    public required IReadOnlyList<string> Activities { get; init; }

    public static LessonResponse From(ServedLesson lesson) => new()
    {
        Id = lesson.Id,
        Kicker = lesson.Kicker,
        Title = lesson.Title,
        Recording = lesson.Recording,
        Activities = lesson.Activities,
    };
}
