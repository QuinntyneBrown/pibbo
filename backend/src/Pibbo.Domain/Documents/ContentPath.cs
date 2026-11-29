using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Pibbo.Domain.Documents;

/// <summary>
/// Where in a document something is: field names joined by dots, list items by index,
/// <c>words.cat.sounds[1]</c>. A name that is not plain is written quoted in brackets, cut short,
/// so a path stays small whatever was sent. Paths sort as a person reads them: <c>[2]</c> before <c>[10]</c>.
/// </summary>
public static class ContentPath
{
    private const int MaxSegment = 64;

    private static readonly JsonSerializerOptions Quoting = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static IComparer<string> Comparer { get; } = new PathComparer();

    public static string Field(string parent, string name)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(name);
        if (IsPlain(name))
        {
            return parent.Length == 0 ? name : $"{parent}.{name}";
        }

        var shown = name.Length > MaxSegment ? name[..MaxSegment] + "…" : name;
        return $"{parent}[{JsonSerializer.Serialize(shown, Quoting)}]";
    }

    public static string Item(string parent, int index) => $"{parent}[{index}]";

    private static bool IsPlain(string name)
    {
        if (name.Length is 0 or > MaxSegment)
        {
            return false;
        }

        foreach (var character in name)
        {
            if (!(char.IsAsciiLetterOrDigit(character) || character is '_' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    private sealed class PathComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null || y is null)
            {
                return x is null ? -1 : 1;
            }

            var left = Tokens(x);
            var right = Tokens(y);
            for (var at = 0; at < Math.Min(left.Count, right.Count); at++)
            {
                var order = CompareToken(left[at], right[at]);
                if (order != 0)
                {
                    return order;
                }
            }

            var byLength = left.Count.CompareTo(right.Count);
            return byLength != 0 ? byLength : string.CompareOrdinal(x, y);
        }

        private static int CompareToken(string left, string right)
        {
            var leftIndex = long.TryParse(left, out var leftNumber) && left.Length < 19;
            var rightIndex = long.TryParse(right, out var rightNumber) && right.Length < 19;
            if (leftIndex && rightIndex)
            {
                return leftNumber.CompareTo(rightNumber);
            }

            return string.CompareOrdinal(left, right);
        }

        private static List<string> Tokens(string path)
        {
            var tokens = new List<string>();
            var current = new StringBuilder();
            foreach (var character in path)
            {
                if (character is '.' or '[' or ']')
                {
                    if (current.Length > 0)
                    {
                        tokens.Add(current.ToString());
                        current.Clear();
                    }

                    continue;
                }

                current.Append(character);
            }

            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
            }

            return tokens;
        }
    }
}
