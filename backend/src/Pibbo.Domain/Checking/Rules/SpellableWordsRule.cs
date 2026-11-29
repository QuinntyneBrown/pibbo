using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>
/// <c>spellable-words</c>: each lexicon word an activity names can be spelt in its boxes: at most
/// <c>boxes</c> sounds, each one letter, and no syllables or word without its e.
/// </summary>
public sealed class SpellableWordsRule : IContentRule
{
    public string Name => "spellable-words";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "words", "boxes").ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        LexiconWords.Validate(kind, options, Name, problems);
        if (!options.TryGetProperty("boxes", out var boxes) || !JsonWhole.TryRead(boxes, out var count) || count is < 1 or > 12)
        {
            problems.Add("The rule spellable-words needs boxes: a whole number from 1 to 12.");
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        if (Lexicon.In(context.Set) is not { } lexicon)
        {
            yield return context.Problem(string.Empty, ContentCodes.RuleSpellableWords, "The lexicon document is not there, so no word can be spelt.");
            yield break;
        }

        JsonWhole.TryRead(context.Options.GetProperty("boxes"), out var boxes);
        foreach (var (path, word) in LexiconWords.Read(context, lexicon))
        {
            var spellable = word is { Sounds: { Count: > 0 } sounds, Syllables: null, WithoutE: null }
                && sounds.Count <= boxes
                && sounds.All(sound => lexicon.Letters.TryGetValue(sound, out var letters) && letters.Length == 1);
            if (!spellable)
            {
                yield return context.Problem(
                    path,
                    ContentCodes.RuleSpellableWords,
                    $"This word must have 1 to {boxes} sounds of one letter each, and no syllables or silent e.");
            }
        }
    }
}
