using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>
/// <c>rhyme-endings</c>: in each set, the word asked about and each rhyme end in the set's ending,
/// no other word does, and no word is in a set twice. A set's fields are named <c>target</c>,
/// <c>end</c>, <c>rhymes</c> and <c>others</c> unless the options name others.
/// </summary>
public sealed class RhymeEndingsRule : IContentRule
{
    public string Name => "rhyme-endings";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "sets", "target", "ending", "rhymes", "others").ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        var sets = RuleOptions.FieldOf(kind, options, Name, "sets", problems);
        if (sets is null)
        {
            return problems;
        }

        if (sets is not ObjectField set)
        {
            problems.Add("The sets of rhyme-endings must name objects: a list of sets.");
            return problems;
        }

        var (target, ending, rhymes, others) = Names(options);
        if (!RuleOptions.HoldsWords(set.Fields.GetValueOrDefault(target)) || !RuleOptions.HoldsWords(set.Fields.GetValueOrDefault(ending)))
        {
            problems.Add("Each set of rhyme-endings needs a word and an ending.");
        }

        if (set.Fields.GetValueOrDefault(rhymes) is not ListField rhymeList || !RuleOptions.HoldsWords(rhymeList.Of)
            || set.Fields.GetValueOrDefault(others) is not ListField otherList || !RuleOptions.HoldsWords(otherList.Of))
        {
            problems.Add("Each set of rhyme-endings needs a list of rhymes and a list of other words.");
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        var (target, ending, rhymes, others) = Names(context.Options);
        foreach (var set in context.Read(context.Text("sets")!))
        {
            if (set.Value.ValueKind != JsonValueKind.Object
                || !set.Value.TryGetProperty(ending, out var endJson)
                || RuleOptions.Word(endJson) is not { } end)
            {
                continue;
            }

            foreach (var problem in CheckSet(context, set.Value, set.Path, end, target, rhymes, others))
            {
                yield return problem;
            }
        }
    }

    private static IEnumerable<ContentProblem> CheckSet(
        RuleContext context,
        JsonElement set,
        string path,
        string end,
        string target,
        string rhymes,
        string others)
    {
        var words = new List<(string Path, string Word, bool Rhymes)>();
        if (set.TryGetProperty(target, out var targetJson) && RuleOptions.Word(targetJson) is { } word)
        {
            words.Add((ContentPath.Field(path, target), word, true));
        }

        if (set.TryGetProperty(rhymes, out var rhymesJson))
        {
            words.AddRange(RuleOptions.Words(rhymesJson, ContentPath.Field(path, rhymes)).Select(rhyme => (rhyme.Path, rhyme.Word, true)));
        }

        if (set.TryGetProperty(others, out var othersJson))
        {
            words.AddRange(RuleOptions.Words(othersJson, ContentPath.Field(path, others)).Select(other => (other.Path, other.Word, false)));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (wordPath, text, shouldRhyme) in words)
        {
            if (!seen.Add(text))
            {
                yield return context.Problem(wordPath, ContentCodes.RuleRhymeEndings, "A word is in this set twice.");
            }
            else if (shouldRhyme && !text.EndsWith(end, StringComparison.Ordinal))
            {
                yield return context.Problem(wordPath, ContentCodes.RuleRhymeEndings, "This word must end in its set's ending.");
            }
            else if (!shouldRhyme && text.EndsWith(end, StringComparison.Ordinal))
            {
                yield return context.Problem(wordPath, ContentCodes.RuleRhymeEndings, "A word that does not rhyme must not end in its set's ending.");
            }
        }
    }

    private static (string Target, string Ending, string Rhymes, string Others) Names(JsonElement options) => (
        RuleOptions.Name(options, "target", "target"),
        RuleOptions.Name(options, "ending", "end"),
        RuleOptions.Name(options, "rhymes", "rhymes"),
        RuleOptions.Name(options, "others", "others"));
}
