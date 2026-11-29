using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class SentenceTilesRuleTests
{
    private static string Kind(string rule = """{ "rule": "sentence-tiles", "sentences": "sentences" }""") => $$"""
        {
          "kind": "sentences",
          "activity": true,
          "definitions": { "tile": { "type": "object", "fields": { "text": { "type": "text", "pattern": "^[A-Za-z]+[.]?$" } } } },
          "fields": {
            "sentences": {
              "type": "list",
              "of": {
                "type": "object",
                "fields": {
                  "text": { "type": "text" },
                  "words": { "type": "list", "of": { "use": "tile" } },
                  "extra": { "use": "tile" },
                  "tiles": { "type": "list", "required": false, "of": { "type": "text" } }
                }
              }
            },
            "name": { "type": "text", "required": false }
          },
          "rules": [{{rule}}]
        }
        """;

    private static IReadOnlyList<Documents.ContentProblem> CheckSentence(string text, string words, string extra) =>
        Check(Catalog(Kind()), Document("sentences", "sentences", $$"""
            {
              "sentences": [
                { "text": "I see the sun.", "words": [{ "text": "I" }, { "text": "see" }, { "text": "the" }, { "text": "sun." }], "extra": { "text": "map" } },
                { "text": "{{text}}", "words": [{{string.Join(", ", words.Split(' ').Select(word => $$"""{ "text": "{{word}}" }"""))}}], "extra": { "text": "{{extra}}" } }
              ]
            }
            """));

    [Fact]
    public void Given_sentences_made_of_their_tiles_When_checked_Then_they_pass()
    {
        Assert.Empty(CheckSentence("The cat can sit.", "The cat can sit.", "hat"));
    }

    [Theory]
    [InlineData("The cat sat.", "The cat can sit.", "hat", "sentences[1].text")]
    [InlineData("the cat can sit.", "the cat can sit.", "hat", "sentences[1].words[0]")]
    [InlineData("The cat can sit", "The cat can sit", "hat", "sentences[1].words[3]")]
    [InlineData("The cat can sit.", "The cat can sit.", "can", "sentences[1].extra")]
    [InlineData("The cat can sit.", "The cat can sit.", "Cat", "sentences[1].extra")]
    [InlineData("The cat cat sat.", "The cat cat sat.", "hat", "sentences[1].words[2]")]
    public void Given_a_sentence_that_breaks_its_tiles_When_checked_Then_the_part_is_named(string text, string words, string extra, string path)
    {
        Assert.Contains(CheckSentence(text, words, extra), problem => problem.Path == path && problem.Code == "rule-sentence-tiles");
    }

    [Fact]
    public void Given_a_sentence_whose_extra_word_is_a_tile_with_its_capital_When_checked_Then_it_is_two_problems_the_extra_and_the_repeat()
    {
        var problems = CheckSentence("The cat sat.", "The cat sat.", "The");

        Assert.Equal(["sentences[1].extra", "sentences[1].extra"], problems.Select(problem => problem.Path));
    }

    [Theory]
    [InlineData("""{ "rule": "sentence-tiles" }""")]
    [InlineData("""{ "rule": "sentence-tiles", "sentences": "name" }""")]
    [InlineData("""{ "rule": "sentence-tiles", "sentences": "sentences", "tiles": "nowhere" }""")]
    [InlineData("""{ "rule": "sentence-tiles", "sentences": "sentences", "extra": "words" }""")]
    [InlineData("""{ "rule": "sentence-tiles", "sentences": "sentences", "text": "words" }""")]
    [InlineData("""{ "rule": "sentence-tiles", "sentences": "sentences", "colour": "red" }""")]
    public void Given_options_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string rule)
    {
        Assert.Contains(KindProblems(Kind(rule)), problem => problem.Path == "rules[0]");
    }
}
