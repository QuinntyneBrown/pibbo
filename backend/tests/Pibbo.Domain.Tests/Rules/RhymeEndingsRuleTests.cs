using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests.Rules;

public sealed class RhymeEndingsRuleTests
{
    private static string Kind(string rule = """{ "rule": "rhyme-endings", "sets": "sets" }""", string end = "end") => $$"""
        {
          "kind": "rhymes",
          "activity": true,
          "fields": {
            "sets": {
              "type": "list",
              "of": {
                "type": "object",
                "fields": {
                  "target": { "type": "key" },
                  "{{end}}": { "type": "text", "pattern": "^[a-z]{1,4}$" },
                  "rhymes": { "type": "list", "of": { "type": "key" } },
                  "others": { "type": "list", "of": { "type": "key" } }
                }
              }
            },
            "name": { "type": "text", "required": false }
          },
          "rules": [{{rule}}]
        }
        """;

    private static IReadOnlyList<Documents.ContentProblem> CheckSets(string sets) =>
        Check(Catalog(Kind()), Document("rhymes", "rhymes", $$"""{ "sets": {{sets}} }"""));

    [Fact]
    public void Given_sets_whose_rhymes_end_in_their_ending_and_others_do_not_When_checked_Then_they_pass()
    {
        Assert.Empty(CheckSets("""[{ "target": "cat", "end": "at", "rhymes": ["hat", "bat"], "others": ["sun", "map"] }, { "target": "map", "end": "ap", "rhymes": ["cap"], "others": ["cat"] }]"""));
    }

    [Theory]
    [InlineData("""[{ "target": "dog", "end": "at", "rhymes": ["hat"], "others": ["sun"] }]""", "sets[0].target")]
    [InlineData("""[{ "target": "cat", "end": "at", "rhymes": ["hat", "hop"], "others": ["sun"] }]""", "sets[0].rhymes[1]")]
    [InlineData("""[{ "target": "cat", "end": "at", "rhymes": ["hat"], "others": ["sun", "bat"] }]""", "sets[0].others[1]")]
    [InlineData("""[{ "target": "cat", "end": "at", "rhymes": ["hat", "cat"], "others": ["sun"] }]""", "sets[0].rhymes[1]")]
    [InlineData("""[{ "target": "cat", "end": "at", "rhymes": ["hat"], "others": ["sun", "sun"] }]""", "sets[0].others[1]")]
    [InlineData("""[{ "target": "map", "end": "ap", "rhymes": ["cap"], "others": ["cat"] }, { "target": "cat", "end": "at", "rhymes": ["hat"], "others": ["map", "cat"] }]""", "sets[1].others[1]")]
    public void Given_a_set_that_breaks_its_ending_When_checked_Then_the_word_is_named(string sets, string path)
    {
        var problem = Assert.Single(CheckSets(sets));

        Assert.Equal((path, "rule-rhyme-endings"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_kind_that_names_its_ending_field_otherwise_When_the_option_names_it_Then_it_is_read()
    {
        var kinds = Catalog(Kind("""{ "rule": "rhyme-endings", "sets": "sets", "ending": "ending" }""", end: "ending"));

        var problems = Check(kinds, Document("rhymes", "rhymes", """{ "sets": [{ "target": "cat", "ending": "at", "rhymes": ["hop"], "others": ["sun"] }] }"""));

        Assert.Equal("sets[0].rhymes[0]", Assert.Single(problems).Path);
    }

    [Theory]
    [InlineData("""{ "rule": "rhyme-endings" }""")]
    [InlineData("""{ "rule": "rhyme-endings", "sets": "name" }""")]
    [InlineData("""{ "rule": "rhyme-endings", "sets": "sets", "ending": "nowhere" }""")]
    [InlineData("""{ "rule": "rhyme-endings", "sets": "sets", "rhymes": "target" }""")]
    [InlineData("""{ "rule": "rhyme-endings", "sets": "sets", "colour": "red" }""")]
    public void Given_options_that_do_not_fit_When_the_kind_is_read_Then_it_is_refused(string rule)
    {
        Assert.Contains(KindProblems(Kind(rule)), problem => problem.Path == "rules[0]");
    }
}
