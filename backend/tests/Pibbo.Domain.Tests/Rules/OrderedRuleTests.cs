using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class OrderedRuleTests
{
    private static string Kind(string rule) => $$"""
        {
          "kind": "compare",
          "fields": {
            "smallest": { "type": "integer" },
            "largest": { "type": "integer", "required": false },
            "rounds": { "type": "object", "fields": { "fewest": { "type": "integer" }, "most": { "type": "integer" } } }
          },
          "rules": [{{rule}}]
        }
        """;

    private static IReadOnlyList<Documents.ContentProblem> Check(string rule, string body) =>
        Fixture.Check(Catalog(Kind(rule)), Document("compare", "compare", body));

    [Theory]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest"] }""", """{ "smallest": 1, "largest": 2, "rounds": { "fewest": 1, "most": 1 } }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest"], "orEqual": true }""", """{ "smallest": 2, "largest": 2, "rounds": { "fewest": 1, "most": 1 } }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["rounds.fewest", "rounds.most"], "orEqual": true }""", """{ "smallest": 9, "rounds": { "fewest": 5, "most": 5 } }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest"] }""", """{ "smallest": 9, "rounds": { "fewest": 1, "most": 1 } }""")]
    public void Given_numbers_in_order_or_one_absent_When_checked_Then_they_pass(string rule, string body)
    {
        Assert.Empty(Check(rule, body));
    }

    [Theory]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest"] }""", """{ "smallest": 3, "largest": 2, "rounds": { "fewest": 1, "most": 1 } }""", "largest")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest"] }""", """{ "smallest": 2, "largest": 2, "rounds": { "fewest": 1, "most": 1 } }""", "largest")]
    [InlineData("""{ "rule": "ordered", "fields": ["rounds.fewest", "rounds.most"], "orEqual": true }""", """{ "smallest": 1, "rounds": { "fewest": 6, "most": 5 } }""", "rounds.most")]
    public void Given_numbers_out_of_order_When_checked_Then_the_second_is_refused(string rule, string body, string path)
    {
        var problem = Assert.Single(Check(rule, body));

        Assert.Equal((path, "rule-ordered"), (problem.Path, problem.Code));
    }

    [Theory]
    [InlineData("""{ "rule": "ordered" }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest"] }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest", "smallest"] }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "rounds"] }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "nowhere"] }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", 3] }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest"], "orEqual": "yes" }""")]
    [InlineData("""{ "rule": "ordered", "fields": ["smallest", "largest"], "colour": "red" }""")]
    public void Given_options_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string rule)
    {
        Assert.Contains(KindProblems(Kind(rule)), problem => problem.Path == "rules[0]");
    }
}
