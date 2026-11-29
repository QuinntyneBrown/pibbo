using System.Collections.Frozen;
using Pibbo.Domain.Checking.Rules;

namespace Pibbo.Domain.Checking;

/// <summary>The content rules a kind may turn on, by name.</summary>
public sealed class RuleLibrary
{
    private readonly FrozenDictionary<string, IContentRule> _rules;

    public RuleLibrary(IEnumerable<IContentRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules.ToFrozenDictionary(rule => rule.Name, StringComparer.Ordinal);
    }

    /// <summary>The rules the content README describes.</summary>
    public static RuleLibrary Standard { get; } = new(
    [
        new OrderedRule(),
        new NumbersRecordedRule(),
        new CoversRule(),
        new WordSpellingRule(),
        new WordsHaveSoundsRule(),
        new SpellableWordsRule(),
        new StoryHoldsWordsRule(),
        new RhymeEndingsRule(),
        new SentenceTilesRule(),
    ]);

    public IEnumerable<string> Names => _rules.Keys.Order(StringComparer.Ordinal);

    public IContentRule? Find(string name) => _rules.GetValueOrDefault(name);
}
