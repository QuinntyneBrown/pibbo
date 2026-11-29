using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class SpellableWordsRuleTests
{
    private static string Kind(string boxes = "3") => $$"""
        {
          "kind": "spell",
          "activity": true,
          "fields": { "words": { "type": "list", "of": { "type": "ref", "to": "lexicon#words", "embed": true, "keyAs": "word" } } },
          "rules": [{ "rule": "spellable-words", "words": "words", "boxes": {{boxes}} }]
        }
        """;

    [Fact]
    public void Given_words_of_at_most_three_one_letter_sounds_When_checked_Then_they_pass()
    {
        Assert.Empty(Check(Catalog(Kind(), LexiconKind), Document("spell", "spell", """{ "words": ["cat", "map", "cap"] }"""), Lexicon()));
    }

    [Theory]
    [InlineData("ship")]
    [InlineData("camp")]
    [InlineData("cape")]
    [InlineData("sunset")]
    [InlineData("mat")]
    public void Given_a_word_that_cannot_be_spelt_in_its_boxes_When_checked_Then_it_is_named(string word)
    {
        var problems = Check(Catalog(Kind(), LexiconKind), Document("spell", "spell", $$"""{ "words": ["cat", "{{word}}"] }"""), Lexicon());

        Assert.Equal(("words[1]", "rule-spellable-words"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("13")]
    [InlineData("2.5")]
    [InlineData("\"3\"")]
    public void Given_boxes_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string boxes)
    {
        Assert.Contains(KindProblems(Kind(boxes), LexiconKind), problem => problem is { Kind: "spell", Path: "rules[0]" });
    }
}
