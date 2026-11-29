using System.Text.Json;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Documents;

/// <summary>
/// The pictures and recordings a document's own body names, found by walking it with its kind's
/// fields, never by matching text: what a release must hold for it, and what uses a file.
/// References are not followed; the entry they name belongs to its own document.
/// </summary>
public static class DocumentAssets
{
    /// <summary>The paths, each once, in ordinal order. A value whose type does not fit its field is skipped.</summary>
    public static IReadOnlyList<string> Of(ContentKind kind, JsonElement body)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var found = new SortedSet<string>(StringComparer.Ordinal);
        Walk(kind.Body, body, found, 0);
        return [.. found];
    }

    private static void Walk(Field field, JsonElement value, SortedSet<string> found, int depth)
    {
        if (depth > Checking.ContentChecker.MaxDepth)
        {
            return;
        }

        switch (field)
        {
            case PictureField or RecordingField when value.ValueKind == JsonValueKind.String:
                found.Add(value.GetString()!);
                break;
            case ObjectField obj when value.ValueKind == JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    if (obj.Fields.TryGetValue(property.Name, out var child))
                    {
                        Walk(child, property.Value, found, depth + 1);
                    }
                }

                break;
            case ListField list when value.ValueKind == JsonValueKind.Array:
                foreach (var item in value.EnumerateArray())
                {
                    Walk(list.Of, item, found, depth + 1);
                }

                break;
            case MapField map when value.ValueKind == JsonValueKind.Object:
                foreach (var entry in value.EnumerateObject())
                {
                    Walk(map.Of, entry.Value, found, depth + 1);
                }

                break;
        }
    }
}
