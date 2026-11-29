using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking;

/// <summary>What a rule reads: the whole set, the document being checked, its kind and the rule's options.</summary>
public sealed record RuleContext(ContentSet Set, ContentDocument Document, ContentKind Kind, JsonElement Options)
{
    /// <summary>The values at a rule's path in the document's body: see <see cref="Read(JsonElement, string)"/>.</summary>
    public IEnumerable<FieldValue> Read(string path) => Read(Document.Body, path);

    /// <summary>
    /// The values at a rule's path: field names joined by dots. A list on the way or at the end
    /// stands for each of its items, so <c>themes.words</c> is every word of every theme; <c>[*]</c>
    /// after a name stands for each value of a map, or each item of a list, explicitly. A value
    /// that is not there is skipped. Each comes with its path in the document.
    /// </summary>
    public static IEnumerable<FieldValue> Read(JsonElement body, string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        IEnumerable<FieldValue> current = [new FieldValue(string.Empty, body)];
        if (path.Length == 0)
        {
            return current;
        }

        foreach (var segment in path.Split('.'))
        {
            var (name, each) = RulePath.Segment(segment);
            current = current.SelectMany(value => Child(value, name));
            if (each == 0)
            {
                current = current.SelectMany(Items);
            }

            for (var at = 0; at < each; at++)
            {
                current = current.SelectMany(Each);
            }
        }

        return current;
    }

    /// <summary>A text option, or null when it is absent or not text.</summary>
    public string? Text(string option) => TextOption(Options, option);

    /// <summary>True only when the option is <c>true</c>.</summary>
    public bool Flag(string option) =>
        Options.ValueKind == JsonValueKind.Object
        && Options.TryGetProperty(option, out var value)
        && value.ValueKind == JsonValueKind.True;

    /// <summary>A document of the set, or null.</summary>
    public ContentDocument? Find(string id) => Set.Find(id);

    public ContentProblem Problem(string path, string code, string message) => new(Document.Id, path, code, message);

    internal static string? TextOption(JsonElement options, string option) =>
        options.ValueKind == JsonValueKind.Object
        && options.TryGetProperty(option, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static IEnumerable<FieldValue> Child(FieldValue value, string name)
    {
        if (value.Value.ValueKind == JsonValueKind.Object && value.Value.TryGetProperty(name, out var child))
        {
            yield return new FieldValue(ContentPath.Field(value.Path, name), child);
        }
    }

    private static IEnumerable<FieldValue> Items(FieldValue value)
    {
        if (value.Value.ValueKind != JsonValueKind.Array)
        {
            yield return value;
            yield break;
        }

        var index = 0;
        foreach (var item in value.Value.EnumerateArray())
        {
            foreach (var inner in Items(new FieldValue(ContentPath.Item(value.Path, index++), item)))
            {
                yield return inner;
            }
        }
    }

    private static IEnumerable<FieldValue> Each(FieldValue value)
    {
        switch (value.Value.ValueKind)
        {
            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in value.Value.EnumerateArray())
                {
                    yield return new FieldValue(ContentPath.Item(value.Path, index++), item);
                }

                break;
            case JsonValueKind.Object:
                foreach (var property in value.Value.EnumerateObject())
                {
                    yield return new FieldValue(ContentPath.Field(value.Path, property.Name), property.Value);
                }

                break;
        }
    }
}

/// <summary>A value of a document and where it is.</summary>
public sealed record FieldValue(string Path, JsonElement Value);
