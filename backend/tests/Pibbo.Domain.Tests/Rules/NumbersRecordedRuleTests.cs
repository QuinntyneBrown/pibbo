using Pibbo.Domain.Checking;
using Pibbo.Domain.Checking.Rules;
using Pibbo.Domain.Documents;
using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class NumbersRecordedRuleTests
{
    private static string Kind(string rule) => $$"""
        {
          "kind": "counting",
          "activity": true,
          "fields": {
            "numbers": { "type": "list", "of": { "type": "integer" } },
            "largest": { "type": "integer" },
            "steps": { "type": "list", "of": { "type": "integer" } },
            "hops": { "type": "integer" },
            "name": { "type": "text", "required": false }
          },
          "rules": [{{rule}}]
        }
        """;

    private const string Body = """{ "numbers": [5, 7], "largest": 4, "steps": [2, 5], "hops": 3 }""";

    private static IReadOnlyList<ContentProblem> Check(string rule, ContentDocument numbers, string body = Body) =>
        Fixture.Check(Catalog(Kind(rule), NumbersKind), Document("counting", "counting", body), numbers);

    private static RuleContext Context(string rule, ContentDocument numbers, string body = Body)
    {
        var catalog = Catalog(Kind(rule), NumbersKind);
        var kind = catalog.Kinds["counting"];
        return new RuleContext(Set(Document("counting", "counting", body), numbers), Document("counting", "counting", body), kind, kind.Rules[0].Options);
    }

    [Theory]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": 3 }""", new[] { 0, 1, 2, 3 })]
    [InlineData("""{ "rule": "numbers-recorded", "from": 1, "to": { "field": "numbers" } }""", new[] { 1, 2, 3, 4, 5, 6, 7 })]
    [InlineData("""{ "rule": "numbers-recorded", "from": 1, "to": { "field": "numbers", "plus": 1 } }""", new[] { 1, 2, 3, 4, 5, 6, 7, 8 })]
    [InlineData("""{ "rule": "numbers-recorded", "from": { "field": "numbers" }, "to": { "field": "largest", "times": 2, "plus": 1 } }""", new[] { 5, 6, 7, 8, 9 })]
    [InlineData("""{ "rule": "numbers-recorded", "steps": "steps", "hops": "hops" }""", new[] { 0, 2, 4, 5, 6, 10, 15 })]
    public void Given_a_document_When_its_numbers_are_asked_for_Then_every_number_it_can_say_is_given(string rule, int[] numbers)
    {
        var context = Context(rule, Numbers([]));

        Assert.Equal(numbers, new NumbersRecordedRule().Numbers(context).Order());
        Assert.Empty(new NumbersRecordedRule().Beats(context));
    }

    [Theory]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": 3 }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 1, "to": { "field": "numbers", "plus": 1 } }""")]
    [InlineData("""{ "rule": "numbers-recorded", "steps": "steps", "hops": "hops" }""")]
    public void Given_every_number_recorded_When_checked_Then_it_passes(string rule)
    {
        Assert.Empty(Check(rule, Numbers(Enumerable.Range(0, 16))));
    }

    [Theory]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": 3 }""", "")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 1, "to": { "field": "numbers", "plus": 1 } }""", "numbers")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": { "field": "largest" } }""", "largest")]
    [InlineData("""{ "rule": "numbers-recorded", "steps": "steps", "hops": "hops" }""", "hops")]
    public void Given_a_number_it_can_say_with_no_recording_When_checked_Then_one_problem_names_where_the_number_comes_from(string rule, string path)
    {
        var problem = Assert.Single(Check(rule, Numbers(Enumerable.Range(0, 16).Where(number => number != 2))));

        Assert.Equal(("counting", path, "rule-numbers-recorded"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_rule_that_needs_beats_When_a_number_has_no_beat_Then_it_is_refused_and_when_each_has_one_it_passes()
    {
        const string Rule = """{ "rule": "numbers-recorded", "from": 1, "to": 3, "beat": true }""";

        Assert.Equal("rule-numbers-recorded", Assert.Single(Check(Rule, Numbers([1, 2, 3]))).Code);
        Assert.Empty(Check(Rule, Numbers([1, 2, 3], beats: true)));
        Assert.Equal([1, 2, 3], new NumbersRecordedRule().Beats(Context(Rule, Numbers([]))).Order());
    }

    [Fact]
    public void Given_no_numbers_document_When_checked_Then_the_rule_says_so()
    {
        var problems = Fixture.Check(Catalog(Kind("""{ "rule": "numbers-recorded", "from": 0, "to": 3 }"""), NumbersKind), Document("counting", "counting", Body));

        Assert.Equal(("", "rule-numbers-recorded"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_range_of_more_numbers_than_the_service_allows_When_checked_Then_it_is_refused_without_counting_them()
    {
        var problem = Assert.Single(Check("""{ "rule": "numbers-recorded", "from": 0, "to": 9000000000000000000 }""", Numbers([0])));

        Assert.Equal("rule-numbers-recorded", problem.Code);
        Assert.Empty(new NumbersRecordedRule().Numbers(Context("""{ "rule": "numbers-recorded", "from": 0, "to": 9000000000000000000 }""", Numbers([]))));
    }

    [Theory]
    [InlineData("""{ "rule": "numbers-recorded" }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0 }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": 3, "steps": "steps", "hops": "hops" }""")]
    [InlineData("""{ "rule": "numbers-recorded", "steps": "steps" }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": { "field": "name" } }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": { "field": "nowhere" } }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": { "field": "largest", "times": 0 } }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": { "field": "largest", "plus": 1.5 } }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": { "field": "largest", "minus": 1 } }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": "largest" }""")]
    [InlineData("""{ "rule": "numbers-recorded", "steps": "name", "hops": "hops" }""")]
    [InlineData("""{ "rule": "numbers-recorded", "steps": "steps", "hops": "numbers" }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": 3, "beat": 1 }""")]
    [InlineData("""{ "rule": "numbers-recorded", "from": 0, "to": 3, "colour": "red" }""")]
    public void Given_options_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string rule)
    {
        Assert.Contains(KindProblems(Kind(rule)), problem => problem.Path == "rules[0]");
    }
}
