using System.Text.Json;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>What the rules that read words of the lexicon share: their <c>words</c> option, a path to references to lexicon words.</summary>
internal static class LexiconWords
{
    public static void Validate(ContentKind kind, JsonElement options, string rule, List<string> problems)
    {
        if (RuleOptions.FieldOf(kind, options, rule, "words", problems) is not (null or RefField { Document: Lexicon.Id, Path: "words", By: null }))
        {
            problems.Add($"The words of {rule} must name references to the lexicon's words.");
        }
    }

    /// <summary>Each word the document names at the words path, with where, and its lexicon entry when there is one.</summary>
    public static IEnumerable<(string Path, LexiconWord Word)> Read(RuleContext context, Lexicon lexicon)
    {
        foreach (var value in context.Read(context.Text("words")!))
        {
            if (RuleOptions.Word(value.Value) is { } word && lexicon.ByWord.TryGetValue(word, out var entry))
            {
                yield return (value.Path, entry);
            }
        }
    }
}
