using System.Text;
using System.Text.Json;
using Pibbo.Application.Seeding;
using Pibbo.Domain.Content;
using Pibbo.Domain.Documents;

namespace Pibbo.Infrastructure.Seeding;

/// <summary>
/// Reads the reviewed content pack: <c>{Root}/pack/documents/&lt;id&gt;.json</c>, each
/// <c>{ id, kind, body }</c>, and the note in <c>pack.json</c>. A file that is not a document is a
/// problem of the pack, never an exception.
/// </summary>
public sealed class ContentPackReader(ContentStoreOptions options)
{
    private const string Pack = "pack";

    private string Documents => Path.Combine(options.PackDirectory, "documents");

    /// <summary>What the pack's files are now, so a pack that failed is read again only once it has changed.</summary>
    public string Fingerprint()
    {
        var text = new StringBuilder();
        foreach (var folder in new[] { options.KindsDirectory, options.PackDirectory, Documents })
        {
            text.Append(folder).Append(Directory.Exists(folder) ? '+' : '-').Append('\n');
        }

        if (Directory.Exists(Documents))
        {
            foreach (var file in Directory.EnumerateFiles(Documents, "*.json").Order(StringComparer.Ordinal))
            {
                var info = new FileInfo(file);
                text.Append(info.Name).Append(' ').Append(info.Length).Append(' ').Append(info.LastWriteTimeUtc.Ticks).Append('\n');
            }
        }

        return text.ToString();
    }

    public async Task<ContentPack> ReadAsync(CancellationToken cancellationToken)
    {
        var documents = new List<ContentDocument>();
        var problems = new List<ContentProblem>();
        if (Directory.Exists(Documents))
        {
            foreach (var file in Directory.EnumerateFiles(Documents, "*.json").Order(StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (await ReadDocumentAsync(file, cancellationToken) is { } document && document.Id == name)
                {
                    documents.Add(document);
                }
                else
                {
                    problems.Add(new ContentProblem(name, string.Empty, ContentCodes.Type, "The file is not a document { id, kind, body } whose id is its name."));
                }
            }
        }

        if (documents.Count == 0 && problems.Count == 0)
        {
            problems.Add(new ContentProblem(Pack, string.Empty, ContentCodes.DocumentMissing, "The content pack holds no document."));
        }

        return new ContentPack(documents, problems, await NoteAsync(cancellationToken));
    }

    private static async Task<ContentDocument?> ReadDocumentAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(file);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = json.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && ContentId.IsWellFormed(id.GetString())
                && root.TryGetProperty("kind", out var kind) && kind.ValueKind == JsonValueKind.String
                && root.TryGetProperty("body", out var body)
                ? new ContentDocument(id.GetString()!, kind.GetString()!, body)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<string> NoteAsync(CancellationToken cancellationToken)
    {
        var file = Path.Combine(options.PackDirectory, "pack.json");
        if (!File.Exists(file))
        {
            return string.Empty;
        }

        try
        {
            await using var stream = File.OpenRead(file);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty("note", out var note)
                && note.ValueKind == JsonValueKind.String
                    ? note.GetString()!
                    : string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }
}
