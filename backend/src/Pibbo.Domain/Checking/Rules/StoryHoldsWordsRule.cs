using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>
/// <c>story-holds-words</c>: each common word is in the story, ignoring capitals and
/// <c>. , ! ? ; :</c>, and the number of times it is there, which the child is told, is in the
/// numbers document.
/// </summary>
public sealed class StoryHoldsWordsRule : IContentRule
{
    public string Name => "story-holds-words";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "story", "words").ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        if (RuleOptions.FieldOf(kind, options, Name, "story", problems) is not (null or TextField))
        {
            problems.Add("The story of story-holds-words must name text.");
        }

        if (RuleOptions.FieldOf(kind, options, Name, "words", problems) is { } words && !RuleOptions.HoldsWords(words))
        {
            problems.Add("The words of story-holds-words must name words: text, keys, references, or objects with a word.");
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        var numbers = NumbersDocument.In(context.Set);
        foreach (var (path, _, times) in Counted(context))
        {
            if (times == 0)
            {
                yield return context.Problem(path, ContentCodes.RuleStoryHoldsWords, "This word is not in the story.");
            }
            else if (numbers is null || !numbers.IsRecorded(times, beat: false))
            {
                yield return context.Problem(
                    path,
                    ContentCodes.RuleStoryHoldsWords,
                    "How many times this word is in the story needs a recording in the numbers document.");
            }
        }
    }

    public IEnumerable<int> Numbers(RuleContext context) =>
        Counted(context).Select(word => word.Times).Where(times => times > 0).Distinct();

    /// <summary>How the story reads a word: lowercase, without <c>. , ! ? ; :</c>.</summary>
    public static string Plain(string word) =>
        string.Concat(word.ToLowerInvariant().Where(character => character is not ('.' or ',' or '!' or '?' or ';' or ':')));

    private static IEnumerable<(string Path, string Word, int Times)> Counted(RuleContext context)
    {
        var story = Values(context, context.Text("story")!)
            .SelectMany(value => value.Word.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Select(Plain)
            .ToList();
        foreach (var (path, word) in Values(context, context.Text("words")!))
        {
            var plain = Plain(word);
            yield return (path, word, story.Count(token => token == plain));
        }
    }

    /// <summary>The words at a path, with where each is.</summary>
    private static IEnumerable<(string Path, string Word)> Values(RuleContext context, string path) =>
        context.Read(path)
            .Select(value => (value.Path, Word: RuleOptions.Word(value.Value)))
            .Where(value => value.Word is not null)
            .Select(value => (value.Path, value.Word!));
}
