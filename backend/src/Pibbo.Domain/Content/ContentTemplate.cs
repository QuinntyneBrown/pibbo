using System.Text;
using System.Text.RegularExpressions;

namespace Pibbo.Domain.Content;

/// <summary>
/// A composed line with named slots, <c>Yes! {answer} toys.</c>: the slots it names, and the text
/// around them, which is checked like any other text.
/// </summary>
public static partial class ContentTemplate
{
    public const string SlotPattern = "^[a-z][A-Za-z0-9]{0,31}$";

    public static bool IsSlotName(string? name) => name is not null && SlotName().IsMatch(name);

    /// <summary>
    /// Reads a template. A <c>{</c> starts a slot only when a <c>}</c> closes it before another
    /// <c>{</c>; any other brace stays in the literal text, where the allow-list refuses it.
    /// </summary>
    public static TemplateReading Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var slots = new List<string>();
        var literal = new StringBuilder(text.Length);
        var wellFormed = true;
        var at = 0;
        while (at < text.Length)
        {
            var open = text.IndexOf('{', at);
            if (open < 0)
            {
                literal.Append(text, at, text.Length - at);
                break;
            }

            var close = text.IndexOf('}', open + 1);
            var nextOpen = text.IndexOf('{', open + 1);
            if (close < 0 || (nextOpen >= 0 && nextOpen < close))
            {
                literal.Append(text, at, open + 1 - at);
                at = open + 1;
                continue;
            }

            literal.Append(text, at, open - at);
            var name = text[(open + 1)..close];
            wellFormed &= IsSlotName(name);
            slots.Add(name);
            at = close + 1;
        }

        return new TemplateReading(slots, literal.ToString(), wellFormed);
    }

    [GeneratedRegex(@"\A[a-z][A-Za-z0-9]{0,31}\z", RegexOptions.CultureInvariant)]
    private static partial Regex SlotName();
}

/// <summary>What a template holds: the slots it names, in order, and its text without them.</summary>
public sealed record TemplateReading(IReadOnlyList<string> Slots, string Literal, bool SlotsWellFormed);
