using Pibbo.Domain.Checking;
using Pibbo.Domain.Checking.Rules;
using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class StoryHoldsWordsRuleTests
{
    private static string Kind(string rule = """{ "rule": "story-holds-words", "story": "story", "words": "words" }""") => $$"""
        {
          "kind": "spot",
          "activity": true,
          "fields": {
            "story": { "type": "list", "of": { "type": "text", "pattern": "^[A-Za-z]+[.,!?;:]?$" } },
            "words": { "type": "list", "of": { "type": "object", "fields": { "word": { "type": "text" } } } },
            "count": { "type": "integer", "required": false }
          },
          "rules": [{{rule}}]
        }
        """;

    private const string Story = """["The", "cat", "is", "on", "the", "mat.", "The", "cat", "is", "up!"]""";

    [Fact]
    public void Given_common_words_each_in_the_story_and_how_many_times_recorded_When_checked_Then_they_pass()
    {
        var problems = Check(Catalog(Kind(), NumbersKind), Document("spot", "spot", $$"""{ "story": {{Story}}, "words": [{ "word": "the" }, { "word": "is" }, { "word": "mat" }] }"""), Numbers([1, 2, 3]));

        Assert.Empty(problems);
    }

    [Fact]
    public void Given_a_document_When_its_numbers_are_asked_for_Then_they_are_how_many_times_each_word_is_in_the_story()
    {
        var kind = Catalog(Kind(), NumbersKind).Kinds["spot"];
        var document = Document("spot", "spot", $$"""{ "story": {{Story}}, "words": [{ "word": "the" }, { "word": "is" }, { "word": "up" }] }""");

        var numbers = new StoryHoldsWordsRule().Numbers(new RuleContext(Set(document), document, kind, kind.Rules[0].Options));

        Assert.Equal([1, 2, 3], numbers.Order());
    }

    [Fact]
    public void Given_a_common_word_not_in_the_story_When_checked_Then_it_is_named()
    {
        var problems = Check(Catalog(Kind(), NumbersKind), Document("spot", "spot", $$"""{ "story": {{Story}}, "words": [{ "word": "the" }, { "word": "dog" }] }"""), Numbers([1, 2, 3]));

        Assert.Equal(("words[1]", "rule-story-holds-words"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_common_word_whose_count_has_no_recording_When_checked_Then_it_is_named()
    {
        var problems = Check(Catalog(Kind(), NumbersKind), Document("spot", "spot", $$"""{ "story": {{Story}}, "words": [{ "word": "the" }, { "word": "cat" }] }"""), Numbers([3]));

        Assert.Equal(("words[1]", "rule-story-holds-words"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Theory]
    [InlineData("""{ "rule": "story-holds-words", "story": "story" }""")]
    [InlineData("""{ "rule": "story-holds-words", "words": "words" }""")]
    [InlineData("""{ "rule": "story-holds-words", "story": "count", "words": "words" }""")]
    [InlineData("""{ "rule": "story-holds-words", "story": "story", "words": "count" }""")]
    [InlineData("""{ "rule": "story-holds-words", "story": "story", "words": "words", "colour": "red" }""")]
    public void Given_options_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string rule)
    {
        Assert.Contains(KindProblems(Kind(rule)), problem => problem.Path == "rules[0]");
    }
}
