using System.Text.RegularExpressions;

namespace Pibbo.Domain.Kinds;

/// <summary>
/// A kind's regular expression for a text, compiled once when the kind is read. It matches the
/// whole text, and it is matched without backtracking, so no pattern can hang the service.
/// </summary>
public sealed class TextPattern
{
    public const int MaxLength = 200;

    private readonly Regex _regex;

    private TextPattern(string source, Regex regex)
    {
        Source = source;
        _regex = regex;
    }

    /// <summary>The pattern as the kind writes it.</summary>
    public string Source { get; }

    /// <summary>Whether the whole text matches. Text is at most 80 characters, so this answers at once; it never throws.</summary>
    public bool IsMatch(string text)
    {
        try
        {
            return _regex.IsMatch(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    /// <summary>The compiled pattern, or null when it is too long, not a regular expression, or needs backtracking.</summary>
    public static TextPattern? TryCreate(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Length is 0 or > MaxLength)
        {
            return null;
        }

        try
        {
            // Compiled alone first: a group it closes but never opened would otherwise close the
            // wrapper below, and the pattern would no longer have to match the whole text.
            _ = new Regex(source, RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
            var regex = new Regex(
                $@"\A(?:{source})\z",
                RegexOptions.NonBacktracking | RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1));
            return new TextPattern(source, regex);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    public override string ToString() => Source;
}
