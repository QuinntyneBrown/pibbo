using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking;

/// <summary>
/// The paths rules name, read against a kind: field names joined by dots, where a list stands for
/// each of its items and <c>[*]</c> after a name for each value of a map or item of a list.
/// </summary>
public static class RulePath
{
    /// <summary>The field of each value at a rule's path, or null when the path names none.</summary>
    public static Field? FieldAt(ContentKind kind, string path)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return ContentKind.FieldAt(kind.Body, path, eachOfList: true);
    }

    internal static (string Name, int Each) Segment(string segment) => ContentKind.Segment(segment);
}
