using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class WordsHaveSoundsRuleTests
{
    private static string Kind(string words = "themes.words") => $$"""
        {
          "kind": "pictures",
          "activity": true,
          "fields": {
            "themes": {
              "type": "list",
              "of": { "type": "object", "fields": { "words": { "type": "list", "of": { "type": "ref", "to": "lexicon#words", "embed": true, "keyAs": "word" } } } }
            },
            "name": { "type": "text", "required": false },
            "sound": { "type": "ref", "to": "lexicon#sounds", "required": false }
          },
          "rules": [{ "rule": "words-have-sounds", "words": "{{words}}" }]
        }
        """;

    [Fact]
    public void Given_words_that_each_have_sounds_When_checked_Then_they_pass()
    {
        var problems = Check(Catalog(Kind(), LexiconKind), Document("pictures", "pictures", """{ "themes": [{ "words": ["cat", "map"] }, { "words": ["ship"] }] }"""), Lexicon());

        Assert.Empty(problems);
    }

    [Fact]
    public void Given_a_word_without_sounds_When_checked_Then_it_is_named_where_the_activity_names_it()
    {
        var problems = Check(Catalog(Kind(), LexiconKind), Document("pictures", "pictures", """{ "themes": [{ "words": ["cat"] }, { "words": ["ship", "mat"] }] }"""), Lexicon());

        var problem = Assert.Single(problems);
        Assert.Equal(("pictures", "themes[1].words[1]", "rule-words-have-sounds"), (problem.Document, problem.Path, problem.Code));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("sound")]
    [InlineData("nowhere")]
    [InlineData("themes")]
    public void Given_a_words_option_that_names_no_references_to_lexicon_words_When_the_kind_is_read_Then_it_is_refused(string words)
    {
        Assert.Contains(KindProblems(Kind(words), LexiconKind), problem => problem is { Kind: "pictures", Path: "rules[0]" });
    }
}
