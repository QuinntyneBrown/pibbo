using System.Text.Json;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking;

/// <summary>
/// How many values a document holds once every embedded entry is filled in, counted the way the
/// resolver builds them, so content that passes the check is never served cut short. Each entry's
/// count is learnt once for the check. It is asked only of a document whose embedding was found to
/// end, and stops counting just past the limit.
/// </summary>
internal sealed class ServedSize(Entries entries)
{
    private readonly Dictionary<(EntryId Entry, RefField Reference), long> _known = [];

    /// <summary>The count, or a number just past <see cref="ContentChecker.MaxServedValues"/> when there are more.</summary>
    public long Of(Field field, JsonElement value, string documentId) => Of(field, value, documentId, 0);

    private long Of(Field field, JsonElement value, string documentId, int depth)
    {
        long size = 1;
        switch (field)
        {
            case ObjectField obj when value.ValueKind == JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    if (obj.Fields.TryGetValue(property.Name, out var child))
                    {
                        size = Add(size, Of(child, property.Value, documentId, depth));
                    }
                }

                break;
            case ListField list when value.ValueKind == JsonValueKind.Array:
                foreach (var item in value.EnumerateArray())
                {
                    size = Add(size, Of(list.Of, item, documentId, depth));
                }

                break;
            case MapField map when value.ValueKind == JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    size = Add(size, Of(map.Of, property.Value, documentId, depth));
                }

                break;
            case RefField { Embed: true } reference when depth < EmbedCycles.MaxDepth:
                size = Add(size, Entry(reference, value, documentId, depth + 1));
                break;
        }

        return size;
    }

    /// <summary>What an embedded entry adds in place of its key: its picked fields, or the entry itself when it is no object.</summary>
    private long Entry(RefField reference, JsonElement value, string documentId, int depth)
    {
        if (Entries.KeyOf(value) is not { } key
            || entries.Find(reference, documentId, out _) is not { } target
            || !target.TryGet(key, out var entry))
        {
            return 0;
        }

        var id = (target.IdOf(key), reference);
        if (_known.TryGetValue(id, out var known))
        {
            return known;
        }

        long size = 0;
        if (target.EntryField is ObjectField fields && entry.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in entry.EnumerateObject())
            {
                if ((reference.Pick.Count == 0 || reference.Pick.Contains(property.Name, StringComparer.Ordinal))
                    && property.Name != reference.KeyAs
                    && fields.Fields.TryGetValue(property.Name, out var child))
                {
                    size = Add(size, Of(child, property.Value, target.Document.Id, depth));
                }
            }
        }
        else
        {
            size = Of(target.EntryField, entry, target.Document.Id, depth);
        }

        _known[id] = size;
        return size;
    }

    private static long Add(long size, long more) => Math.Min(size + more, ContentChecker.MaxServedValues + 1L);
}
