using Pibbo.Domain.Checking;
using Pibbo.Domain.Kinds;
using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests;

public sealed class ReferenceTests
{
    private static readonly KindCatalog Kinds = Catalog(
        """
        {
          "kind": "things",
          "singleton": "things",
          "fields": {
            "things": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "name": { "type": "text" }, "picture": { "type": "picture" } } } }
          }
        }
        """,
        """
        {
          "kind": "catalogue",
          "singleton": "catalogue",
          "fields": {
            "groups": { "type": "list", "unique": "id", "of": { "type": "object", "fields": { "id": { "type": "id" } } } },
            "activities": {
              "type": "list",
              "unique": "id",
              "of": { "type": "object", "fields": { "id": { "type": "document", "activity": true }, "group": { "type": "ref", "to": "#groups", "by": "id" } } }
            }
          }
        }
        """,
        """
        {
          "kind": "counting",
          "activity": true,
          "fields": {
            "toys": { "type": "list", "of": { "type": "ref", "to": "things#things", "embed": true, "keyAs": "kind", "pick": ["name"] } },
            "howMany": { "type": "map", "required": false, "complete": true, "keys": { "type": "ref", "to": "things#things" }, "of": { "type": "text" } },
            "next": { "type": "document", "required": false, "kinds": ["counting"] }
          }
        }
        """,
        """
        {
          "kind": "lexicon",
          "singleton": "lexicon",
          "fields": {
            "sounds": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "letters": { "type": "text" } } } },
            "words": {
              "type": "map",
              "keys": { "type": "text", "pattern": "^[a-z]+$" },
              "of": {
                "type": "object",
                "fields": {
                  "sounds": { "type": "list", "required": false, "of": { "type": "ref", "to": "#sounds", "embed": true } },
                  "withoutE": { "type": "ref", "to": "#words", "embed": true, "keyAs": "word", "required": false }
                }
              }
            }
          }
        }
        """);

    private const string Things = """{ "things": { "teddy": { "name": "teddy", "picture": "/pictures/cat.jpg" }, "duck": { "name": "duck", "picture": "/pictures/dog.jpg" } } }""";

    private const string Catalogue = """{ "groups": [{ "id": "count" }], "activities": [{ "id": "count-the-toys", "group": "count" }] }""";

    [Fact]
    public void Given_references_to_entries_that_exist_When_checked_Then_they_pass()
    {
        var problems = Check(
            Kinds,
            Document("things", "things", Things),
            Document("catalogue", "catalogue", Catalogue),
            Document("count-the-toys", "counting", """{ "toys": ["teddy", "duck"], "howMany": { "teddy": "How many teddies?", "duck": "How many ducks?" }, "next": "count-the-toys" }"""));

        Assert.Empty(problems);
    }

    [Fact]
    public void Given_a_reference_to_a_key_a_map_does_not_hold_When_checked_Then_the_reference_is_missing()
    {
        var problems = Check(Kinds, Document("things", "things", Things), Document("count-the-toys", "counting", """{ "toys": ["teddy", "lion"] }"""));

        var problem = Assert.Single(problems);
        Assert.Equal(("count-the-toys", "toys[1]", "reference-missing"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_reference_to_a_document_that_is_not_there_When_checked_Then_the_reference_is_missing()
    {
        var problem = Assert.Single(Check(Kinds, Document("count-the-toys", "counting", """{ "toys": ["teddy"] }""")));

        Assert.Equal(("toys[0]", "reference-missing"), (problem.Path, problem.Code));
        Assert.Contains("not there", problem.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("1.5")]
    public void Given_a_reference_that_is_not_a_key_When_checked_Then_it_is_a_type_problem(string value)
    {
        var problems = Check(Kinds, Document("things", "things", Things), Document("count-the-toys", "counting", $$"""{ "toys": [{{value}}] }"""));

        Assert.Equal(("toys[0]", "type"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_reference_by_an_item_field_of_a_list_in_the_same_document_When_checked_Then_it_is_found_by_that_field()
    {
        var problems = Check(
            Kinds,
            Document("count-the-toys", "counting", """{ "toys": [] }"""),
            Document("catalogue", "catalogue", """{ "groups": [{ "id": "count" }], "activities": [{ "id": "count-the-toys", "group": "read" }] }"""));

        var problem = Assert.Single(problems);
        Assert.Equal(("catalogue", "activities[0].group", "reference-missing"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_an_entry_another_document_refers_to_When_it_is_removed_Then_the_document_that_uses_it_has_a_problem()
    {
        var set = Set(Document("things", "things", Things), Document("count-the-toys", "counting", """{ "toys": ["duck"] }"""));

        var after = set.With([Document("things", "things", """{ "things": { "teddy": { "name": "teddy", "picture": "/pictures/cat.jpg" } } }""")], []);

        var problem = Assert.Single(new ContentChecker(Kinds, RuleLibrary.Standard).Check(after));
        Assert.Equal(("count-the-toys", "toys[0]", "reference-missing"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_document_another_refers_to_When_it_is_removed_Then_the_document_that_uses_it_has_a_problem()
    {
        var set = Set(Document("things", "things", Things), Document("count-the-toys", "counting", """{ "toys": ["duck"] }"""));

        var problem = Assert.Single(new ContentChecker(Kinds, RuleLibrary.Standard).Check(set.With([], ["things"])));

        Assert.Equal(("count-the-toys", "toys[0]", "reference-missing"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_map_whose_keys_are_references_When_a_key_names_no_entry_Then_the_reference_is_missing()
    {
        var problems = Check(
            Kinds,
            Document("things", "things", Things),
            Document("count-the-toys", "counting", """{ "toys": [], "howMany": { "teddy": "How many?", "duck": "How many?", "lion": "How many?" } }"""));

        var problem = Assert.Single(problems);
        Assert.Equal(("howMany.lion", "reference-missing"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_complete_map_When_an_entry_of_its_target_has_no_entry_Then_the_map_is_incomplete_naming_where()
    {
        var problems = Check(
            Kinds,
            Document("things", "things", Things),
            Document("count-the-toys", "counting", """{ "toys": [], "howMany": { "teddy": "How many?" } }"""));

        var problem = Assert.Single(problems);
        Assert.Equal(("howMany.duck", "map-incomplete"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_document_field_When_the_document_is_not_there_Then_the_document_is_missing()
    {
        var problems = Check(Kinds, Document("catalogue", "catalogue", """{ "groups": [{ "id": "count" }], "activities": [{ "id": "count-the-ducks", "group": "count" }] }"""));

        Assert.Equal(("activities[0].id", "document-missing"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_document_field_for_an_activity_When_the_document_is_not_an_activity_Then_its_kind_is_wrong()
    {
        var problems = Check(
            Kinds,
            Document("things", "things", Things),
            Document("catalogue", "catalogue", """{ "groups": [{ "id": "count" }], "activities": [{ "id": "things", "group": "count" }] }"""));

        Assert.Equal(("catalogue", "activities[0].id", "document-kind"), (Assert.Single(problems).Document, problems[0].Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_document_field_with_kinds_When_the_document_is_of_another_kind_Then_its_kind_is_wrong()
    {
        var problems = Check(
            Kinds,
            Document("things", "things", Things),
            Document("count-the-toys", "counting", """{ "toys": [], "next": "things" }"""));

        Assert.Equal(("next", "document-kind"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Theory]
    [InlineData("\"Things\"", "id-malformed")]
    [InlineData("3", "type")]
    public void Given_a_document_field_that_is_not_an_id_When_checked_Then_it_is_refused(string value, string code)
    {
        var problems = Check(Kinds, Document("count-the-toys", "counting", $$"""{ "toys": [], "next": {{value}} }"""));

        Assert.Equal(("next", code), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_same_document_reference_When_the_entry_is_there_Then_it_passes_and_when_not_it_is_missing()
    {
        var problems = Check(Kinds, Document("lexicon", "lexicon", """
            {
              "sounds": { "c": { "letters": "c" }, "a": { "letters": "a" }, "t": { "letters": "t" } },
              "words": { "cat": { "sounds": ["c", "a", "t"] }, "dog": { "sounds": ["d"] } }
            }
            """));

        Assert.Equal(("words.dog.sounds[0]", "reference-missing"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_an_embedded_reference_to_its_own_entry_When_checked_Then_it_goes_round_in_a_circle()
    {
        var problems = Check(Kinds, Document("lexicon", "lexicon", """
            { "sounds": { "a": { "letters": "a" } }, "words": { "ape": { "sounds": ["a"], "withoutE": "ape" } } }
            """));

        Assert.Equal(("words.ape.withoutE", "reference-cycle"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_two_entries_that_embed_each_other_When_checked_Then_each_reference_goes_round_in_a_circle()
    {
        var problems = Check(Kinds, Document("lexicon", "lexicon", """
            { "sounds": {}, "words": { "cape": { "withoutE": "cap" }, "cap": { "withoutE": "cape" }, "tape": { "withoutE": "cap" } } }
            """));

        Assert.Equal(
            [("words.cap.withoutE", "reference-cycle"), ("words.cape.withoutE", "reference-cycle"), ("words.tape.withoutE", "reference-cycle")],
            problems.Select(problem => (problem.Path, problem.Code)));
    }

    [Fact]
    public void Given_embedded_references_in_a_chain_that_ends_When_checked_Then_they_pass()
    {
        var problems = Check(Kinds, Document("lexicon", "lexicon", """
            { "sounds": { "a": { "letters": "a" } }, "words": { "a": { "sounds": ["a"] }, "ab": { "withoutE": "a" }, "abc": { "withoutE": "ab" } } }
            """));

        Assert.Empty(problems);
    }

    [Fact]
    public void Given_a_chain_of_embedded_references_deeper_than_16_When_checked_Then_it_is_refused()
    {
        var words = string.Join(", ", Enumerable.Range(0, 20).Select(index => $$"""
            "{{Word(index)}}": { {{(index == 0 ? string.Empty : $"\"withoutE\": \"{Word(index - 1)}\"")}} }
            """));

        var problems = Check(Kinds, Document("lexicon", "lexicon", $$"""{ "sounds": {}, "words": { {{words}} } }"""));

        Assert.Contains(problems, problem => problem is { Path: "words.aaaaaaaaaaaaaaaaaaaa.withoutE", Code: "reference-cycle" });
        Assert.DoesNotContain(problems, problem => problem.Path == "words.aa.withoutE");
        Assert.DoesNotContain(problems, problem => problem.Path == "words.aaaaaaaaaaaaaaaa.withoutE");

        static string Word(int index) => new('a', index + 1);
    }
    [Fact]
    public void Given_many_documents_whose_embedded_chains_all_end_When_the_whole_set_is_checked_Then_they_pass()
    {
        var kinds = Catalog("""
            { "kind": "chain", "fields": { "m": { "type": "map", "max": 1000, "of": { "type": "object", "fields": { "n": { "type": "ref", "to": "#m", "embed": true, "required": false } } }, "keys": { "type": "key" } } } }
            """);
        var documents = Enumerable.Range(0, 14).Select(number =>
        {
            var entries = Enumerable.Range(0, 1000).Select(index => index % 10 == 9 ? $"\"e{index}\": {{}}" : $"\"e{index}\": {{ \"n\": \"e{index + 1}\" }}");
            return Document($"c{number}", "chain", $"{{ \"m\": {{ {string.Join(", ", entries)} }} }}");
        }).ToArray();

        var checker = new ContentChecker(kinds, RuleLibrary.Standard);

        Assert.Empty(checker.Check(Set(documents)));
        Assert.Empty(checker.Check(Set(documents), "c13"));
    }

    private const string ShopKinds = """
        { "kind": "shop", "fields": { "m": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "name": { "type": "text" } } } } } }
        """;

    [Theory]
    [InlineData("\"keyAs\": \"name\"")]
    [InlineData("\"pick\": [\"nope\"]")]
    [InlineData("\"by\": \"name\"")]
    public void Given_a_reference_to_a_document_that_is_no_singleton_When_its_options_do_not_fit_the_entry_Then_it_is_refused_at_check_time(string options)
    {
        var kinds = Catalog(ShopKinds, $$"""{ "kind": "a", "fields": { "t": { "type": "ref", "to": "shop-1#m", "embed": true, {{options}} } } }""");

        var problems = Check(kinds, Document("shop-1", "shop", """{ "m": { "k": { "name": "Teddy" } } }"""), Document("a", "a", """{ "t": "k" }"""));

        var problem = Assert.Single(problems);
        Assert.Equal(("a", "t", "type"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_reference_to_a_document_that_is_no_singleton_When_its_options_fit_Then_it_passes()
    {
        var kinds = Catalog(ShopKinds, """{ "kind": "a", "fields": { "t": { "type": "ref", "to": "shop-1#m", "embed": true, "keyAs": "kind", "pick": ["name"] } } }""");

        Assert.Empty(Check(kinds, Document("shop-1", "shop", """{ "m": { "k": { "name": "Teddy" } } }"""), Document("a", "a", """{ "t": "k" }""")));
    }

    [Fact]
    public void Given_a_reference_to_a_list_that_repeats_the_key_When_checked_Then_the_reference_is_refused()
    {
        var kinds = Catalog("""
            {
              "kind": "plain",
              "fields": {
                "l": { "type": "list", "of": { "type": "object", "fields": { "id": { "type": "id" }, "name": { "type": "text" } } } },
                "r": { "type": "ref", "to": "#l", "by": "id", "embed": true }
              }
            }
            """);

        var problems = Check(kinds, Document("plain", "plain", """{ "l": [{ "id": "x", "name": "First" }, { "id": "x", "name": "Second" }], "r": "x" }"""));

        Assert.Equal(("r", "list-unique"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_complete_map_When_the_document_its_keys_refer_to_is_not_there_Then_the_reference_is_missing()
    {
        var kinds = Catalog("""
            { "kind": "c", "fields": { "lines": { "type": "map", "complete": true, "keys": { "type": "ref", "to": "gone#sounds" }, "of": { "type": "text" } } } }
            """);

        var problem = Assert.Single(Check(kinds, Document("c", "c", """{ "lines": { } }""")));

        Assert.Equal(("lines", "reference-missing"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_reference_written_as_a_number_When_the_keys_are_not_numbers_Then_it_is_a_type_problem()
    {
        var kinds = Catalog("""
            {
              "kind": "plain",
              "fields": {
                "s": { "type": "map", "keys": { "type": "text" }, "of": { "type": "text" } },
                "r": { "type": "ref", "to": "#s" }
              }
            }
            """);

        var problems = Check(kinds, Document("plain", "plain", """{ "s": { "5": "five" }, "r": 5 }"""));

        Assert.Equal(("r", "type"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_reference_written_as_a_number_When_the_keys_are_whole_numbers_Then_it_passes()
    {
        var kinds = Catalog(NumbersKind, """{ "kind": "plain", "fields": { "r": { "type": "ref", "to": "numbers#numbers" } } }""");

        Assert.Empty(Check(kinds, Numbers([5]), Document("plain", "plain", """{ "r": 5 }""")));
    }

    [Fact]
    public void Given_a_reference_written_as_minus_zero_When_checked_Then_it_is_a_type_problem()
    {
        var kinds = Catalog(NumbersKind, """{ "kind": "plain", "fields": { "r": { "type": "ref", "to": "numbers#numbers" } } }""");

        var problems = Check(kinds, Numbers([0]), Document("plain", "plain", """{ "r": -0 }"""));

        Assert.Equal(("r", "type"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_document_whose_body_is_not_valid_unicode_When_another_refers_to_it_Then_the_check_answers_with_problems()
    {
        var problems = Check(
            Kinds,
            Document("things", "things", """{ "things": { "\ud800": { "name": "teddy", "picture": "/pictures/cat.jpg" } } }"""),
            Document("count-the-toys", "counting", """{ "toys": ["teddy"] }"""));

        Assert.Contains(problems, problem => problem is { Document: "things", Code: "type" });
        Assert.Contains(problems, problem => problem is { Document: "count-the-toys", Path: "toys[0]", Code: "reference-missing" });
    }
}
