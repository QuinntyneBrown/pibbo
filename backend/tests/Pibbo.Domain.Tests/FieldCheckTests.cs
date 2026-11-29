using System.Text;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Documents;
using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests;

public sealed class FieldCheckTests
{
    private const string Text = """{ "type": "text" }""";

    public static TheoryData<string, string> ValuesThatPass() => new()
    {
        { Text, "\"Let’s count: one, two…\"" },
        { Text, $"\"{new string('a', 80)}\"" },
        { """{ "type": "text", "min": 2, "max": 3, "pattern": "^[a-z]+$" }""", "\"cat\"" },
        { """{ "type": "template", "slots": ["answer"] }""", "\"Yes! {answer} toys.\"" },
        { """{ "type": "template", "slots": ["answer"] }""", "\"Yes!\"" },
        { """{ "type": "key" }""", "\"a_e\"" },
        { """{ "type": "key" }""", "\"1-up\"" },
        { """{ "type": "id" }""", "\"count-the-toys\"" },
        { """{ "type": "integer", "min": 1, "max": 10 }""", "1" },
        { """{ "type": "integer", "min": 1, "max": 10 }""", "10" },
        { """{ "type": "integer", "min": -5, "max": 0 }""", "-5" },
        { """{ "type": "boolean" }""", "false" },
        { """{ "type": "choice", "of": ["tap", "ask"] }""", "\"ask\"" },
        { """{ "type": "recording" }""", "\"/recordings/cat.wav\"" },
        { """{ "type": "picture" }""", "\"/pictures/cat.jpg\"" },
        { """{ "type": "list", "min": 1, "max": 2, "unique": true, "of": { "type": "integer" } }""", "[1, 2]" },
        { """{ "type": "list", "of": { "type": "integer" } }""", "[]" },
        { """{ "type": "list", "unique": "id", "of": { "type": "object", "fields": { "id": { "type": "id" }, "n": { "type": "integer" } } } }""", """[{ "id": "a", "n": 1 }, { "id": "b", "n": 1 }]""" },
        { """{ "type": "object", "fields": { "b": { "type": "key" }, "c": { "type": "key", "required": false } } }""", """{ "b": "x" }""" },
        { """{ "type": "object", "exactlyOne": ["b", "c"], "fields": { "b": { "type": "key", "required": false }, "c": { "type": "key", "required": false } } }""", """{ "c": "x" }""" },
        { """{ "type": "map", "min": 1, "max": 2, "keys": { "type": "key" }, "of": { "type": "integer" } }""", """{ "a": 1, "b_c": 2 }""" },
        { """{ "type": "map", "keys": { "type": "integer", "min": 0, "max": 100 }, "of": { "type": "key" } }""", """{ "0": "z", "10": "t", "100": "h" }""" },
        { """{ "type": "map", "keys": { "type": "integer", "min": -5, "max": 5 }, "of": { "type": "key" } }""", """{ "-5": "z" }""" },
        { """{ "type": "map", "keys": { "type": "text", "pattern": "^[a-z]+$" }, "of": { "type": "key" } }""", """{ "cat": "c" }""" },
        { """{ "type": "map", "keys": { "type": "id" }, "of": { "type": "key" } }""", """{ "count-the-toys": "c" }""" },
        { """{ "type": "map", "keys": { "type": "choice", "of": ["tap", "ask"] }, "of": { "type": "key" } }""", """{ "tap": "t" }""" },
    };

    [Theory]
    [MemberData(nameof(ValuesThatPass))]
    public void Given_a_value_of_its_fields_type_and_options_When_checked_Then_it_passes(string field, string value)
    {
        Assert.Empty(CheckOne(field, value));
    }

    public static TheoryData<string, string, string, string> ValuesThatFail() => new()
    {
        // text
        { Text, "\"\"", "a", "text-length" },
        { Text, $"\"{new string('a', 81)}\"", "a", "text-length" },
        { """{ "type": "text", "max": 3 }""", "\"cats\"", "a", "text-length" },
        { """{ "type": "text", "min": 2 }""", "\"c\"", "a", "text-length" },
        { Text, "\"<b>cat</b>\"", "a", "text-characters" },
        { Text, "\"cat 😀\"", "a", "text-characters" },
        { Text, "\" cat\"", "a", "text-characters" },
        { Text, "\"cat \"", "a", "text-characters" },
        { Text, "\"{answer}\"", "a", "text-characters" },
        { """{ "type": "text", "pattern": "^[a-z]+$" }""", "\"Cat\"", "a", "text-pattern" },
        { Text, "3", "a", "type" },
        { Text, "null", "a", "type" },
        { Text, "[\"cat\"]", "a", "type" },

        // template
        { """{ "type": "template", "slots": ["answer"] }""", "\"Yes! {other} toys.\"", "a", "template-slot" },
        { """{ "type": "template", "slots": ["answer"] }""", "\"Yes! {Answer} toys.\"", "a", "template-slot" },
        { """{ "type": "template" }""", "\"Yes! {answer} toys.\"", "a", "template-slot" },
        { """{ "type": "template", "slots": ["answer"] }""", "\"Yes! {answer toys.\"", "a", "text-characters" },
        { """{ "type": "template", "slots": ["answer"] }""", "\"Yes! <{answer}>\"", "a", "text-characters" },
        { """{ "type": "template", "slots": ["answer"] }""", "\" {answer}\"", "a", "text-characters" },
        { """{ "type": "template", "slots": ["answer"], "max": 10 }""", "\"Yes! {answer} toys.\"", "a", "text-length" },
        { """{ "type": "template" }""", "\"\"", "a", "text-length" },
        { """{ "type": "template" }""", "false", "a", "type" },

        // key and id
        { """{ "type": "key" }""", "\"Cat\"", "a", "key-malformed" },
        { """{ "type": "key" }""", "\"-cat\"", "a", "key-malformed" },
        { """{ "type": "key" }""", "\"\"", "a", "key-malformed" },
        { """{ "type": "key" }""", $"\"{new string('a', 65)}\"", "a", "key-malformed" },
        { """{ "type": "key" }""", "\"cat\\n\"", "a", "key-malformed" },
        { """{ "type": "key" }""", "1", "a", "type" },
        { """{ "type": "id" }""", "\"Count\"", "a", "id-malformed" },
        { """{ "type": "id" }""", "\"a_b\"", "a", "id-malformed" },
        { """{ "type": "id" }""", $"\"{new string('a', 65)}\"", "a", "id-malformed" },
        { """{ "type": "id" }""", "true", "a", "type" },

        // integer
        { """{ "type": "integer", "min": 1, "max": 10 }""", "0", "a", "number-range" },
        { """{ "type": "integer", "min": 1, "max": 10 }""", "11", "a", "number-range" },
        { """{ "type": "integer", "min": 1, "max": 10 }""", "-0", "a", "number-range" },
        { """{ "type": "integer" }""", "1.5", "a", "type" },
        { """{ "type": "integer" }""", "5.0", "a", "type" },
        { """{ "type": "integer" }""", "1e1", "a", "type" },
        { """{ "type": "integer" }""", "1E1", "a", "type" },
        { """{ "type": "integer" }""", "99999999999999999999", "a", "type" },
        { """{ "type": "integer" }""", "\"5\"", "a", "type" },

        // boolean and choice
        { """{ "type": "boolean" }""", "\"true\"", "a", "type" },
        { """{ "type": "boolean" }""", "1", "a", "type" },
        { """{ "type": "choice", "of": ["tap", "ask"] }""", "\"Tap\"", "a", "choice" },
        { """{ "type": "choice", "of": ["tap", "ask"] }""", "\"\"", "a", "choice" },
        { """{ "type": "choice", "of": ["tap", "ask"] }""", "1", "a", "type" },

        // recording and picture
        { """{ "type": "recording" }""", "\"/recordings/bird.wav\"", "a", "asset-missing" },
        { """{ "type": "recording" }""", "\"/pictures/cat.jpg\"", "a", "asset-path" },
        { """{ "type": "recording" }""", "\"recordings/cat.wav\"", "a", "asset-path" },
        { """{ "type": "recording" }""", "\"/recordings/../cat.wav\"", "a", "asset-path" },
        { """{ "type": "recording" }""", "\"/recordings/cat.jpg\"", "a", "asset-path" },
        { """{ "type": "recording" }""", "\"/recordings/cat\"", "a", "asset-path" },
        { """{ "type": "recording" }""", "\"/recordings/cat.wav?v=1\"", "a", "asset-path" },
        { """{ "type": "recording" }""", "\"https://example.com/cat.wav\"", "a", "asset-path" },
        { """{ "type": "recording" }""", "1", "a", "type" },
        { """{ "type": "picture" }""", "\"/recordings/cat.wav\"", "a", "asset-path" },
        { """{ "type": "picture" }""", "\"/pictures/bird.jpg\"", "a", "asset-missing" },
        { """{ "type": "picture" }""", "\"/pictures/cat.wav\"", "a", "asset-path" },

        // list
        { """{ "type": "list", "min": 1, "of": { "type": "integer" } }""", "[]", "a", "list-size" },
        { """{ "type": "list", "max": 2, "of": { "type": "integer" } }""", "[1, 2, 3]", "a", "list-size" },
        { """{ "type": "list", "unique": true, "of": { "type": "integer" } }""", "[1, 2, 1]", "a[2]", "list-unique" },
        { """{ "type": "list", "unique": true, "of": { "type": "object", "fields": { "b": { "type": "integer" }, "c": { "type": "integer" } } } }""", """[{ "b": 1, "c": 2 }, { "c": 2, "b": 1 }]""", "a[1]", "list-unique" },
        { """{ "type": "list", "unique": "id", "of": { "type": "object", "fields": { "id": { "type": "id" }, "n": { "type": "integer" } } } }""", """[{ "id": "a", "n": 1 }, { "id": "a", "n": 2 }]""", "a[1].id", "list-unique" },
        { """{ "type": "list", "of": { "type": "integer" } }""", "{}", "a", "type" },
        { """{ "type": "list", "of": { "type": "integer" } }""", "[1, \"2\"]", "a[1]", "type" },

        // object
        { """{ "type": "object", "fields": { "b": { "type": "key" } } }""", "{}", "a.b", "field-missing" },
        { """{ "type": "object", "fields": { "b": { "type": "key" } } }""", """{ "b": "x", "c": "y" }""", "a.c", "field-unknown" },
        { """{ "type": "object", "fields": { "b": { "type": "key" } } }""", """{ "b": "x", "b": "y" }""", "a.b", "type" },
        { """{ "type": "object", "fields": { "b": { "type": "key" } } }""", "\"b\"", "a", "type" },
        { """{ "type": "object", "fields": { "b": { "type": "key", "required": false } } }""", """{ "b": null }""", "a.b", "type" },
        { """{ "type": "object", "exactlyOne": ["b", "c"], "fields": { "b": { "type": "key", "required": false }, "c": { "type": "key", "required": false } } }""", "{}", "a", "exactly-one" },
        { """{ "type": "object", "exactlyOne": ["b", "c"], "fields": { "b": { "type": "key", "required": false }, "c": { "type": "key", "required": false } } }""", """{ "b": "x", "c": "y" }""", "a", "exactly-one" },

        // map
        { """{ "type": "map", "min": 1, "keys": { "type": "key" }, "of": { "type": "integer" } }""", "{}", "a", "map-size" },
        { """{ "type": "map", "max": 1, "keys": { "type": "key" }, "of": { "type": "integer" } }""", """{ "b": 1, "c": 2 }""", "a", "map-size" },
        { """{ "type": "map", "keys": { "type": "key" }, "of": { "type": "integer" } }""", """{ "B": 1 }""", "a.B", "map-key" },
        { """{ "type": "map", "keys": { "type": "key" }, "of": { "type": "integer" } }""", """{ "b": "1" }""", "a.b", "type" },
        { """{ "type": "map", "keys": { "type": "key" }, "of": { "type": "integer" } }""", """{ "b": 1, "b": 2 }""", "a.b", "type" },
        { """{ "type": "map", "keys": { "type": "key" }, "of": { "type": "integer" } }""", "[]", "a", "type" },
        { """{ "type": "map", "keys": { "type": "integer", "max": 100 }, "of": { "type": "key" } }""", """{ "05": "f" }""", "a.05", "map-key" },
        { """{ "type": "map", "keys": { "type": "integer", "max": 100 }, "of": { "type": "key" } }""", """{ "101": "f" }""", "a.101", "map-key" },
        { """{ "type": "map", "keys": { "type": "integer", "max": 100 }, "of": { "type": "key" } }""", """{ "-1": "f" }""", "a.-1", "map-key" },
        { """{ "type": "map", "keys": { "type": "integer", "max": 100 }, "of": { "type": "key" } }""", """{ "1.0": "f" }""", "a[\"1.0\"]", "map-key" },
        { """{ "type": "map", "keys": { "type": "integer", "max": 100 }, "of": { "type": "key" } }""", """{ "five": "f" }""", "a.five", "map-key" },
        { """{ "type": "map", "keys": { "type": "text", "pattern": "^[a-z]+$" }, "of": { "type": "key" } }""", """{ "Cat": "c" }""", "a.Cat", "map-key" },
        { """{ "type": "map", "keys": { "type": "text" }, "of": { "type": "key" } }""", """{ "<b>": "c" }""", "a[\"<b>\"]", "map-key" },
        { """{ "type": "map", "keys": { "type": "id" }, "of": { "type": "key" } }""", """{ "a_b": "c" }""", "a.a_b", "map-key" },
        { """{ "type": "map", "keys": { "type": "choice", "of": ["tap"] }, "of": { "type": "key" } }""", """{ "ask": "c" }""", "a.ask", "map-key" },
    };

    [Theory]
    [MemberData(nameof(ValuesThatFail))]
    public void Given_a_value_outside_its_fields_type_or_options_When_checked_Then_one_problem_names_where_with_the_code(
        string field,
        string value,
        string path,
        string code)
    {
        var problems = CheckOne(field, value);

        Assert.Contains(problems, problem => problem.Path == path && problem.Code == code);
        Assert.All(problems, problem => Assert.Equal("sample", problem.Document));
        Assert.All(problems, problem => Assert.Contains(problem.Code, Codes));
    }

    [Fact]
    public void Given_a_required_field_that_is_absent_and_an_optional_one_When_checked_Then_only_the_required_one_is_missing()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": { "a": { "type": "key" }, "b": { "type": "key", "required": false } } }""");

        var problem = Assert.Single(Check(kinds, Document("sample", "sample", "{}")));

        Assert.Equal(new ContentProblem("sample", "a", "field-missing", problem.Message), problem);
    }

    [Fact]
    public void Given_a_field_the_kind_does_not_name_When_checked_Then_it_is_unknown()
    {
        var problem = Assert.Single(CheckOne("""{ "type": "key" }""", "\"x\", \"colour\": \"red\""));

        Assert.Equal(("colour", "field-unknown"), (problem.Path, problem.Code));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"body\"")]
    [InlineData("null")]
    public void Given_a_body_that_is_not_an_object_When_checked_Then_the_document_has_a_type_problem(string body)
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": {} }""");

        var problem = Assert.Single(Check(kinds, Document("sample", "sample", body)));

        Assert.Equal(("", "type"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_document_of_a_kind_that_does_not_exist_When_checked_Then_its_kind_is_unknown()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": {} }""");

        var problem = Assert.Single(Check(kinds, Document("sample", "nowhere", """{ "a": 1 }""")));

        Assert.Equal(("", "kind-unknown"), (problem.Path, problem.Code));
    }

    [Theory]
    [InlineData("Sample")]
    [InlineData("a_b")]
    [InlineData("")]
    public void Given_a_document_whose_id_is_malformed_When_checked_Then_its_id_is_malformed(string id)
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": {} }""");

        Assert.Contains(Check(kinds, Document(id, "sample", "{}")), problem => problem is { Path: "", Code: "id-malformed" });
    }

    [Fact]
    public void Given_a_singleton_kind_When_a_document_of_it_has_another_id_Then_it_is_refused()
    {
        var kinds = Catalog("""{ "kind": "lexicon", "singleton": "lexicon", "fields": {} }""");

        var problem = Assert.Single(Check(kinds, Document("words", "lexicon", "{}")));

        Assert.Equal(("words", "", "singleton"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_the_id_of_a_singleton_When_a_document_of_another_kind_has_it_Then_it_is_refused()
    {
        var kinds = Catalog(
            """{ "kind": "lexicon", "singleton": "lexicon", "fields": {} }""",
            """{ "kind": "sample", "fields": {} }""");

        var problem = Assert.Single(Check(kinds, Document("lexicon", "sample", "{}")));

        Assert.Equal(("lexicon", "", "singleton"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_body_nested_deeper_than_16_When_checked_Then_one_type_problem_and_nothing_else()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": {} }""");
        var body = string.Concat(Enumerable.Repeat("{\"a\":", 17)) + "1" + new string('}', 17);

        var problem = Assert.Single(Check(kinds, Document("sample", "sample", body)));

        Assert.Equal(("", "type"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_body_nested_16_deep_When_checked_Then_it_is_checked_against_its_kind()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": {} }""");
        var body = string.Concat(Enumerable.Repeat("{\"a\":", 16)) + "1" + new string('}', 16);

        var problem = Assert.Single(Check(kinds, Document("sample", "sample", body)));

        Assert.Equal(("a", "field-unknown"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_body_of_more_than_5000_values_When_checked_Then_one_type_problem_and_nothing_else()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": { "a": { "type": "list", "max": 1000, "of": { "type": "integer" } } } }""");
        var body = $$"""{ "a": [{{string.Join(",", Enumerable.Repeat("\"x\"", 100_000))}}] }""";

        var problem = Assert.Single(Check(kinds, Document("sample", "sample", body)));

        Assert.Equal(("", "type"), (problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_hostile_body_When_checked_Then_problems_come_back_and_no_message_repeats_what_was_sent()
    {
        var kinds = Catalog("""
            {
              "kind": "sample",
              "fields": {
                "text": { "type": "text", "pattern": "^[a-z]+$" },
                "line": { "type": "template", "slots": ["answer"] },
                "key": { "type": "key" },
                "id": { "type": "id" },
                "count": { "type": "integer", "max": 10 },
                "shape": { "type": "choice", "of": ["tap"] },
                "recording": { "type": "recording" },
                "list": { "type": "list", "max": 2, "unique": true, "of": { "type": "text" } },
                "map": { "type": "map", "keys": { "type": "key" }, "of": { "type": "text" } },
                "thing": { "type": "ref", "to": "#map" },
                "other": { "type": "document" }
              }
            }
            """);
        const string Sent = "Zebra";
        var body = $$"""
            {
              "text": "{{Sent}}<script>",
              "line": "{{{Sent}}} {answer}",
              "key": "{{Sent}}",
              "id": "{{Sent}}",
              "count": 12345678,
              "shape": "{{Sent}}",
              "recording": "/recordings/{{Sent}}.wav",
              "list": ["{{Sent}}!", "{{Sent}}!", "{{Sent}}!"],
              "map": { "{{Sent}}": "<{{Sent}}>", "ok": "{{Sent}}<" },
              "thing": "{{Sent}}",
              "other": "zebra-doc",
              "{{Sent}}": "{{Sent}}",
              "text": "again"
            }
            """;

        var problems = Check(kinds, Document("sample", "sample", body));

        Assert.True(problems.Count >= 12);
        Assert.All(problems, problem => Assert.DoesNotContain(Sent, problem.Message, StringComparison.OrdinalIgnoreCase));
        Assert.All(problems, problem => Assert.DoesNotContain("12345678", problem.Message, StringComparison.Ordinal));
        Assert.All(problems, problem => Assert.DoesNotContain("zebra-doc", problem.Message, StringComparison.Ordinal));
        Assert.All(problems, problem => Assert.Contains(problem.Code, Codes));
    }

    [Fact]
    public void Given_a_long_unknown_field_name_When_checked_Then_its_path_is_cut_short()
    {
        var name = new string('x', 10_000);

        var problem = Assert.Single(CheckOne("""{ "type": "key" }""", $"\"x\", \"{name}\": 1"));

        Assert.True(problem.Path.Length < 100);
    }

    [Fact]
    public void Given_several_documents_with_problems_When_checked_Then_problems_come_by_document_id_then_path_in_reading_order()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": { "a": { "type": "list", "of": { "type": "key" } }, "b": { "type": "key" } } }""");

        var problems = Check(
            kinds,
            Document("two", "sample", """{ "b": "B", "a": ["X", "x", "x", "x", "x", "x", "x", "x", "x", "x", "x", "Y"] }"""),
            Document("one", "sample", """{ "b": "B", "a": [] }"""));

        Assert.Equal(
            [("one", "b"), ("two", "a[0]"), ("two", "a[11]"), ("two", "b")],
            problems.Select(problem => (problem.Document, problem.Path)));
    }

    [Fact]
    public void Given_the_same_set_When_checked_twice_Then_the_problems_are_the_same()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": { "a": { "type": "map", "keys": { "type": "key" }, "of": { "type": "integer" } } } }""");
        var set = Set(Document("sample", "sample", """{ "a": { "Z": "1", "A": "2", "m": 3 } }"""));
        var checker = new ContentChecker(kinds, RuleLibrary.Standard);

        Assert.Equal(checker.Check(set), checker.Check(set));
    }

    [Fact]
    public void Given_one_document_of_a_set_When_it_alone_is_checked_Then_only_its_problems_come_back()
    {
        var kinds = Catalog("""{ "kind": "sample", "fields": { "b": { "type": "key" } } }""");
        var set = Set(Document("one", "sample", """{ "b": "B" }"""), Document("two", "sample", """{ "b": "B" }"""));

        var problems = new ContentChecker(kinds, RuleLibrary.Standard).Check(set, "two");

        Assert.Equal("two", Assert.Single(problems).Document);
    }

    [Fact]
    public void Given_a_text_with_every_character_class_When_checked_Then_each_problem_message_is_a_plain_sentence()
    {
        var problems = CheckOne(Text, $"\"{new StringBuilder().Append('<', 81)}\"");

        Assert.All(problems, problem => Assert.Matches("^[A-Z][^<>{}]*\\.$", problem.Message));
    }

    internal static readonly string[] Codes =
    [
        "kind-unknown", "id-malformed", "singleton", "field-unknown", "field-missing", "type", "text-length",
        "text-characters", "text-pattern", "template-slot", "key-malformed", "number-range", "choice", "list-size",
        "list-unique", "map-size", "map-key", "map-incomplete", "exactly-one", "asset-path", "asset-missing",
        "reference-missing", "reference-cycle", "document-missing", "document-kind", "rule-ordered",
        "rule-numbers-recorded", "rule-covers", "rule-word-spelling", "rule-words-have-sounds", "rule-spellable-words",
        "rule-story-holds-words", "rule-rhyme-endings", "rule-sentence-tiles",
    ];
    [Theory]
    [InlineData("""{ "type": "text" }""", "\"\\ud800\"", "a")]
    [InlineData("""{ "type": "text" }""", "\"a\\udc00b\"", "a")]
    [InlineData("""{ "type": "map", "keys": { "type": "text" }, "of": { "type": "integer" } }""", "{ \"\\ud800\": 1 }", "a")]
    [InlineData("""{ "type": "object", "fields": { "b": { "type": "integer" } } }""", "{ \"b\": 1, \"\\ud800\": 1 }", "a")]
    public void Given_text_that_is_not_valid_unicode_When_checked_Then_one_type_problem_comes_back_and_nothing_throws(string field, string value, string path)
    {
        var problem = Assert.Single(CheckOne(field, value));

        Assert.Equal("type", problem.Code);
        Assert.StartsWith(path, problem.Path, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_minus_zero_for_a_whole_number_When_checked_Then_it_is_a_type_problem()
    {
        Assert.Equal("type", Assert.Single(CheckOne("""{ "type": "integer" }""", "-0")).Code);
    }

    [Theory]
    [InlineData("\"𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀𝐀\"")]
    public void Given_text_of_characters_outside_the_basic_plane_When_checked_Then_its_length_counts_characters(string value)
    {
        Assert.DoesNotContain(CheckOne("""{ "type": "text" }""", value), problem => problem.Code == "text-length");
    }
}
