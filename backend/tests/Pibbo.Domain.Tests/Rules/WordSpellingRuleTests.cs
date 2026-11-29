using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class WordSpellingRuleTests
{
    private static IReadOnlyList<Documents.ContentProblem> CheckWords(string words) =>
        Check(Catalog(LexiconKind), Lexicon(words));

    [Fact]
    public void Given_words_their_sounds_syllables_and_silent_e_spell_When_checked_Then_they_pass()
    {
        Assert.Empty(Check(Catalog(LexiconKind), Lexicon()));
    }

    [Theory]
    [InlineData("""{ "cat": { "sounds": ["c", "a"] } }""", "words.cat.sounds")]
    [InlineData("""{ "cat": { "sounds": ["c", "t", "a"] } }""", "words.cat.sounds")]
    [InlineData("""{ "cap": { "sounds": ["c", "a", "p"] }, "cape": { "sounds": ["c", "a_e", "p", "e"], "withoutE": "cap" } }""", "words.cape.sounds")]
    [InlineData("""{ "cat": { "sounds": ["c", "a", "t"] }, "cape": { "sounds": ["c", "a_e", "p"], "withoutE": "cat" } }""", "words.cape.withoutE")]
    [InlineData("""{ "cap": { "sounds": ["c", "a", "p"] }, "capt": { "sounds": ["c", "a", "p"], "withoutE": "cap" } }""", "words.capt.withoutE")]
    [InlineData("""{ "cap": { "sounds": ["c", "a", "p"] }, "camp": { "sounds": ["c", "a", "m", "p"] }, "campe": { "sounds": ["c", "a", "m", "p"], "withoutE": "cap" } }""", "words.campe.withoutE")]
    [InlineData("""{ "cap": {}, "cape": { "sounds": ["c", "a_e", "p"], "withoutE": "cap" } }""", "words.cape.withoutE")]
    [InlineData("""{ "sunset": { "sounds": ["s", "u", "n", "s", "e", "t"], "syllables": [{ "letters": "sun", "sounds": ["s", "u", "n"] }, { "letters": "sat", "sounds": ["s", "a", "t"] }] } }""", "words.sunset.syllables")]
    [InlineData("""{ "sunset": { "sounds": ["s", "u", "n", "s", "e", "t"], "syllables": [{ "letters": "sun", "sounds": ["s", "u", "n"] }, { "letters": "set", "sounds": ["s", "a", "t"] }] } }""", "words.sunset.syllables[1].sounds")]
    [InlineData("""{ "mapcap": { "sounds": ["m", "a", "p", "c", "a", "p"], "syllables": [{ "letters": "map", "sounds": ["m", "a_e", "p"] }, { "letters": "cap", "sounds": ["c", "a", "p"] }] } }""", "words.mapcap.syllables")]
    [InlineData("""{ "sunset": { "syllables": [{ "letters": "sun", "sounds": ["s", "u", "n"] }, { "letters": "set", "sounds": ["s", "e", "t"] }] } }""", "words.sunset.sounds")]
    public void Given_a_word_that_does_not_spell_When_checked_Then_the_part_that_does_not_is_named(string words, string path)
    {
        Assert.Contains(CheckWords(words), problem => problem.Path == path && problem.Code == "rule-word-spelling");
    }

    [Fact]
    public void Given_a_syllable_whose_sounds_do_not_spell_it_but_still_make_the_word_When_checked_Then_only_that_syllable_is_named()
    {
        var problems = CheckWords("""{ "sunset": { "sounds": ["s", "u", "n", "s", "e", "t"], "syllables": [{ "letters": "sun", "sounds": ["s", "u", "n", "s"] }, { "letters": "set", "sounds": ["e", "t"] }] } }""");

        Assert.Equal(["words.sunset.syllables[0].sounds", "words.sunset.syllables[1].sounds"], problems.Select(problem => problem.Path));
    }

    [Theory]
    [InlineData("""{ "rule": "word-spelling", "strict": true }""", "lexicon")]
    [InlineData("""{ "rule": "word-spelling" }""", "other")]
    public void Given_options_or_a_kind_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string rule, string singleton)
    {
        var kind = LexiconKind
            .Replace("""[{ "rule": "word-spelling" }]""", $"[{rule}]", StringComparison.Ordinal)
            .Replace("\"singleton\": \"lexicon\"", $"\"singleton\": \"{singleton}\"", StringComparison.Ordinal);

        Assert.Contains(KindProblems(kind), problem => problem.Path == "rules[0]");
    }
}
