using System.Text.Json;

namespace Pibbo.Domain.Kinds;

/// <summary>
/// A reviewed definition of what documents of one kind hold: their fields, the rules that apply
/// to them, whether one is an activity and the only id one may have.
/// </summary>
public sealed class ContentKind(
    string name,
    string? title,
    string? description,
    bool isActivity,
    string? singleton,
    ObjectField body,
    IReadOnlyList<RuleUse> rules,
    JsonElement source)
{
    public string Name { get; } = name;

    public string? Title { get; } = title;

    public string? Description { get; } = description;

    public bool IsActivity { get; } = isActivity;

    /// <summary>The only id a document of this kind may have, or null for any id.</summary>
    public string? Singleton { get; } = singleton;

    public ObjectField Body { get; } = body;

    public IReadOnlyList<RuleUse> Rules { get; } = rules;

    /// <summary>The kind file with the shared definitions it uses merged in: what an editor's form is drawn from.</summary>
    public JsonElement Source { get; } = source.Clone();

    /// <summary>
    /// The field at a path of field names joined by dots, where <c>[*]</c> after a name stands for
    /// each item of a list or each value of a map: <c>sets[*].target</c>. Null when there is none.
    /// </summary>
    public Field? FieldAt(string path) => FieldAt(Body, path);

    public static Field? FieldAt(ObjectField body, string path) => FieldAt(body, path, eachOfList: false);

    /// <summary>
    /// The field at a path; with <paramref name="eachOfList"/>, a list named without <c>[*]</c>
    /// also stands for each of its items, as a rule's path reads it.
    /// </summary>
    internal static Field? FieldAt(ObjectField body, string path, bool eachOfList)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        Field current = body;
        foreach (var segment in path.Split('.'))
        {
            var (name, each) = Segment(segment);
            if (current is not ObjectField parent || !parent.Fields.TryGetValue(name, out var field))
            {
                return null;
            }

            current = field;
            if (eachOfList && each == 0)
            {
                while (current is ListField list)
                {
                    current = list.Of;
                }
            }

            for (var at = 0; at < each; at++)
            {
                switch (current)
                {
                    case ListField list:
                        current = list.Of;
                        break;
                    case MapField map:
                        current = map.Of;
                        break;
                    default:
                        return null;
                }
            }
        }

        return current;
    }

    /// <summary>A path segment's field name, and how many <c>[*]</c> follow it.</summary>
    internal static (string Name, int Each) Segment(string segment)
    {
        var each = 0;
        while (segment.EndsWith("[*]", StringComparison.Ordinal))
        {
            segment = segment[..^3];
            each++;
        }

        return (segment, each);
    }
}
