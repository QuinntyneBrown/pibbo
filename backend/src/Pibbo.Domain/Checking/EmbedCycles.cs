using System.Text.Json;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking;

/// <summary>
/// Whether filling in an embedded entry would never end, or go deeper than the service follows: it
/// embeds, directly or through others, an entry already being filled in. How deep each entry's
/// embedding goes is learnt once and kept for the check; the work budget is for one reference, so
/// how much else the set holds never makes a reference look endless.
/// </summary>
internal sealed class EmbedCycles(Entries entries)
{
    public const int MaxDepth = 16;
    private const int MaxVisits = 10_000;

    private const int Endless = int.MaxValue;

    private readonly Dictionary<EntryId, int> _known = [];
    private readonly HashSet<EntryId> _open = [];
    private int _visits;

    /// <summary>True when embedding this entry goes round in a circle, or deeper than the service follows.</summary>
    public bool Cycles(EntryContainer container, string key, JsonElement entry)
    {
        _visits = 0;
        return Height(container, key, entry).Height > MaxDepth;
    }

    /// <summary>The embedded references in a value read with its field, with the document their own references are made from.</summary>
    public static IEnumerable<(RefField Reference, JsonElement Value)> Embedded(Field field, JsonElement value, int depth = 0)
    {
        if (depth > MaxDepth)
        {
            yield break;
        }

        switch (field)
        {
            case RefField { Embed: true } reference:
                yield return (reference, value);
                break;
            case ObjectField obj when value.ValueKind == JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    if (obj.Fields.TryGetValue(property.Name, out var child))
                    {
                        foreach (var found in Embedded(child, property.Value, depth + 1))
                        {
                            yield return found;
                        }
                    }
                }

                break;
            case ListField list when value.ValueKind == JsonValueKind.Array:
                foreach (var item in value.EnumerateArray())
                {
                    foreach (var found in Embedded(list.Of, item, depth + 1))
                    {
                        yield return found;
                    }
                }

                break;
            case MapField map when value.ValueKind == JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    foreach (var found in Embedded(map.Of, property.Value, depth + 1))
                    {
                        yield return found;
                    }
                }

                break;
        }
    }

    /// <summary>
    /// How many entries deep embedding this one goes, or <see cref="Endless"/>. A height cut short
    /// by the depth or the budget is not exact, so it is not kept: the same entry met nearer the
    /// top may be shallow enough.
    /// </summary>
    private (int Height, bool Exact) Height(EntryContainer container, string key, JsonElement entry)
    {
        var id = container.IdOf(key);
        if (_known.TryGetValue(id, out var known))
        {
            return (known, true);
        }

        if (_open.Contains(id))
        {
            return (Endless, true);
        }

        if (_open.Count > MaxDepth || ++_visits > MaxVisits)
        {
            return (Endless, false);
        }

        _open.Add(id);
        var height = 1;
        var exact = true;
        foreach (var (reference, value) in Embedded(container.EntryField, entry))
        {
            if (entries.Find(reference, container.Document.Id, out _) is { } target
                && Entries.KeyOf(value) is { } targetKey
                && target.TryGet(targetKey, out var targetEntry))
            {
                var below = Height(target, targetKey, targetEntry);
                exact &= below.Exact;
                height = below.Height == Endless ? Endless : Math.Max(height, below.Height + 1);
                if (height == Endless)
                {
                    break;
                }
            }
        }

        _open.Remove(id);
        if (exact)
        {
            _known[id] = height;
        }

        return (height, exact);
    }
}
