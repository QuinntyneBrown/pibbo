using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>
/// <c>word-spelling</c>: in the lexicon, a word's sounds spell it (with a final e when it has a word
/// without its e); its syllables spell it, each syllable's sounds spell the syllable, and together
/// they are the word's sounds; the word without its e is the word less its e, with as many sounds.
/// </summary>
public sealed class WordSpellingRule : IContentRule
{
    public string Name => "word-spelling";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        foreach (var problem in RuleOptions.Only(Name, options))
        {
            yield return problem;
        }

        if (kind.Singleton != Lexicon.Id || kind.FieldAt("sounds") is not MapField || kind.FieldAt("words") is not MapField)
        {
            yield return "The rule word-spelling is for the lexicon's kind, with maps of sounds and words.";
        }
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        if (Lexicon.In(context.Set) is not { } lexicon)
        {
            yield return context.Problem(string.Empty, ContentCodes.RuleWordSpelling, "The lexicon document is not there, so no word can be spelt.");
            yield break;
        }

        foreach (var word in lexicon.Words)
        {
            var path = ContentPath.Field("words", word.Word);
            if (word.Sounds is { } sounds && lexicon.Spell(sounds) + (word.WithoutE is null ? string.Empty : "e") != word.Word)
            {
                yield return Problem(context, ContentPath.Field(path, "sounds"), "A word's sounds do not spell it.");
            }

            if (word.Syllables is { } syllables)
            {
                foreach (var problem in Syllables(context, lexicon, word, syllables, path))
                {
                    yield return problem;
                }
            }

            if (word.WithoutE is { } withoutE)
            {
                var shorter = lexicon.ByWord.GetValueOrDefault(withoutE);
                if (!word.Word.EndsWith('e') || withoutE != word.Word[..^1])
                {
                    yield return Problem(context, ContentPath.Field(path, "withoutE"), "A word without its e must be the word less its final e.");
                }
                else if (word.Sounds is null || shorter?.Sounds is null || word.Sounds.Count != shorter.Sounds.Count)
                {
                    yield return Problem(context, ContentPath.Field(path, "withoutE"), "A word and the word without its e must have as many sounds.");
                }
            }
        }
    }

    private static IEnumerable<ContentProblem> Syllables(RuleContext context, Lexicon lexicon, LexiconWord word, IReadOnlyList<LexiconSyllable> syllables, string path)
    {
        var syllablesPath = ContentPath.Field(path, "syllables");
        if (string.Concat(syllables.Select(syllable => syllable.Letters)) != word.Word)
        {
            yield return Problem(context, syllablesPath, "A word's syllables do not spell it.");
        }

        for (var index = 0; index < syllables.Count; index++)
        {
            if (lexicon.Spell(syllables[index].Sounds) != syllables[index].Letters)
            {
                yield return Problem(context, ContentPath.Field(ContentPath.Item(syllablesPath, index), "sounds"), "A syllable's sounds do not spell it.");
            }
        }

        if (word.Sounds is null)
        {
            yield return Problem(context, ContentPath.Field(path, "sounds"), "A word with syllables needs its sounds.");
        }
        else if (!syllables.SelectMany(syllable => syllable.Sounds).SequenceEqual(word.Sounds, StringComparer.Ordinal))
        {
            yield return Problem(context, syllablesPath, "A word's syllables' sounds together must be its sounds.");
        }
    }

    private static ContentProblem Problem(RuleContext context, string path, string message) =>
        context.Problem(path, ContentCodes.RuleWordSpelling, message);
}
