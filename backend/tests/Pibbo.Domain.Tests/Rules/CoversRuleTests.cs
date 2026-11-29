using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class CoversRuleTests
{
    private static string Kind(string rule) => $$"""
        {
          "kind": "skip",
          "fields": {
            "steps": { "type": "list", "of": { "type": "integer" } },
            "hops": { "type": "integer" },
            "hopBy": { "type": "map", "keys": { "type": "integer" }, "of": { "type": "text" } }
          },
          "rules": [{{rule}}]
        }
        """;

    private const string Rule = """{ "rule": "covers", "map": "hopBy", "keys": "steps" }""";

    [Fact]
    public void Given_a_map_with_an_entry_for_each_value_When_checked_Then_it_passes()
    {
        Assert.Empty(Check(Catalog(Kind(Rule)), Document("skip", "skip", """{ "steps": [2, 5], "hops": 3, "hopBy": { "2": "By two", "5": "By five", "10": "By ten" } }""")));
    }

    [Fact]
    public void Given_a_map_without_an_entry_for_a_value_When_checked_Then_the_missing_entry_is_named()
    {
        var problem = Assert.Single(Check(Catalog(Kind(Rule)), Document("skip", "skip", """{ "steps": [2, 5], "hops": 3, "hopBy": { "2": "By two" } }""")));

        Assert.Equal(("hopBy.5", "rule-covers"), (problem.Path, problem.Code));
    }

    [Theory]
    [InlineData("""{ "rule": "covers", "map": "steps", "keys": "steps" }""")]
    [InlineData("""{ "rule": "covers", "map": "hopBy", "keys": "hopBy" }""")]
    [InlineData("""{ "rule": "covers", "map": "hopBy" }""")]
    [InlineData("""{ "rule": "covers", "keys": "steps" }""")]
    [InlineData("""{ "rule": "covers", "map": "nowhere", "keys": "steps" }""")]
    [InlineData("""{ "rule": "covers", "map": "hopBy", "keys": "steps", "colour": "red" }""")]
    public void Given_options_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string rule)
    {
        Assert.Contains(KindProblems(Kind(rule)), problem => problem.Path == "rules[0]");
    }
}
