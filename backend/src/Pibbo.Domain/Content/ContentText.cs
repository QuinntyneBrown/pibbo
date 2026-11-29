using System.Text;

namespace Pibbo.Domain.Content;

/// <summary>
/// Text a child is shown and that is spoken: 1 to 80 characters from an allow-list of letters,
/// digits, spaces and a few marks. Nothing that markup, a template or a script needs, and nothing
/// a child cannot see: no combining or invisible character, so two texts that look the same are
/// the same.
/// </summary>
public static class ContentText
{
    public const int MaxLength = 80;
    public const string AllowedMarks = "'’‘“”-–—?!.,:;…+_♪/·";
    public const string Allowed = "letters, digits, spaces and ' ’ ‘ “ ” - – — ? ! . , : ; … + _ ♪ / ·";

    /// <summary>Hangul fillers: letters to Unicode, but drawn as nothing.</summary>
    private const string InvisibleLetters = "ᅟᅠㅤﾠ";

    /// <summary>How many characters the text holds: each Unicode scalar value counts once.</summary>
    public static int LengthOf(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var length = 0;
        foreach (var _ in text.EnumerateRunes())
        {
            length++;
        }

        return length;
    }

    public static bool HasAllowedLength(string? text) =>
        !string.IsNullOrWhiteSpace(text) && LengthOf(text) <= MaxLength;

    /// <summary>Text never begins or ends with a space: a space at an edge is invisible and spoken as nothing.</summary>
    public static bool HasNoOuterSpace(string? text) =>
        text is not null && (text.Length == 0 || (!char.IsWhiteSpace(text[0]) && !char.IsWhiteSpace(text[^1])));

    /// <summary>
    /// Every character is on the allow-list and the text is in its composed form (NFC), so an
    /// accented letter is one letter and never a letter and a combining mark.
    /// </summary>
    public static bool HasOnlyAllowedCharacters(string? text) =>
        text is not null && text.EnumerateRunes().All(IsAllowed) && text.IsNormalized(NormalizationForm.FormC);

    private static bool IsAllowed(Rune rune) =>
        rune.Value == ' '
        || ((Rune.IsLetter(rune) || Rune.IsDigit(rune)) && !(rune.IsBmp && InvisibleLetters.Contains((char)rune.Value)))
        || (rune.IsBmp && AllowedMarks.Contains((char)rune.Value));
}
