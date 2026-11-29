using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary><c>words-have-sounds</c>: each lexicon word an activity names has its sounds, so it can be sounded out.</summary>
public sealed class WordsHaveSoundsRule : IContentRule
{
    public string Name => "words-have-sounds";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "words").ToList();
        if (problems.Count == 0)
        {
            LexiconWords.Validate(kind, options, Name, problems);
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        if (Lexicon.In(context.Set) is not { } lexicon)
        {
            yield return context.Problem(string.Empty, ContentCodes.RuleWordsHaveSounds, "The lexicon document is not there, so no word has sounds.");
            yield break;
        }

        foreach (var (path, word) in LexiconWords.Read(context, lexicon))
        {
            if (word.Sounds is not { Count: > 0 })
            {
                yield return context.Problem(path, ContentCodes.RuleWordsHaveSounds, "This word has no sounds in the lexicon.");
            }
        }
    }
}
