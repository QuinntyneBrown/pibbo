using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>What the rules share in checking their options against a kind and reading the values they name.</summary>
internal static class RuleOptions
{
    /// <summary>A problem for each option that is not one of these, or for options that are not an object.</summary>
    public static IEnumerable<string> Only(string rule, JsonElement options, params string[] names)
    {
        if (options.ValueKind != JsonValueKind.Object)
        {
            yield return $"The options of the rule {rule} must be an object.";
            yield break;
        }

        foreach (var property in options.EnumerateObject())
        {
            if (!names.Contains(property.Name, StringComparer.Ordinal))
            {
                yield return $"The rule {rule} has no option of that name.";
            }
        }
    }

    /// <summary>The field a path option names in the kind, with a problem when the option is absent, not text or names no field.</summary>
    public static Field? FieldOf(ContentKind kind, JsonElement options, string rule, string option, List<string> problems)
    {
        var path = RuleContext.TextOption(options, option);
        if (path is null)
        {
            problems.Add($"The rule {rule} needs {option}: the path of a field.");
            return null;
        }

        var field = RulePath.FieldAt(kind, path);
        if (field is null)
        {
            problems.Add($"The {option} of the rule {rule} names no field of the kind.");
        }

        return field;
    }

    /// <summary>
    /// Whether a field's values are words a rule can compare: text, a key, an id, a choice, a
    /// reference's key, or an object whose <c>word</c> or <c>text</c> is one of those.
    /// </summary>
    public static bool HoldsWords(Field? field) => field switch
    {
        TextField or KeyField or IdField or ChoiceField or RefField => true,
        ObjectField obj => WordField(obj) is TextField or KeyField or IdField or ChoiceField or RefField,
        _ => false,
    };

    /// <summary>Whether a field holds words, itself or as the items of a list.</summary>
    public static bool HoldsWordList(Field? field) => field is ListField list ? HoldsWordList(list.Of) : HoldsWords(field);

    /// <summary>The name of an item field an option gives, or its default.</summary>
    public static string Name(JsonElement options, string option, string fallback) => RuleContext.TextOption(options, option) ?? fallback;

    /// <summary>A value as a word: a string as it is, or an object's <c>word</c> or <c>text</c>; anything else is none.</summary>
    public static string? Word(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Object when value.TryGetProperty("word", out var word) => Word(word.ValueKind == JsonValueKind.Object ? default : word),
        JsonValueKind.Object when value.TryGetProperty("text", out var text) => Word(text.ValueKind == JsonValueKind.Object ? default : text),
        _ => null,
    };

    private static Field? WordField(ObjectField obj) => obj.Fields.GetValueOrDefault("word") ?? obj.Fields.GetValueOrDefault("text");

    /// <summary>The words of a list value, with their paths.</summary>
    public static IEnumerable<(string Path, string Word)> Words(JsonElement list, string path)
    {
        if (list.ValueKind != JsonValueKind.Array)
        {
            yield break;
        }

        var index = 0;
        foreach (var item in list.EnumerateArray())
        {
            var itemPath = ContentPath.Item(path, index++);
            if (Word(item) is { } word)
            {
                yield return (itemPath, word);
            }
        }
    }
}
