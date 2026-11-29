using System.Text.RegularExpressions;

namespace Pibbo.Domain.Content;

/// <summary>A short name content uses as a key, such as a sound's: a lowercase letter or digit, then lowercase letters, digits, _ and -, 64 at most.</summary>
public static partial class ContentKey
{
    public const string Pattern = "^[a-z0-9][a-z0-9_-]{0,63}$";

    public static bool IsWellFormed(string? key) => key is not null && WellFormed().IsMatch(key);

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9_-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex WellFormed();
}
