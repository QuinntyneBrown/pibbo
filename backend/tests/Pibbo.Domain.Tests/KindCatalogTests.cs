using System.Text.Json;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Tests;

public sealed class KindCatalogTests
{
    [Fact]
    public void Given_a_kind_of_every_field_type_When_read_Then_each_field_is_read_with_its_options()
    {
        var result = Read(("sample", """
            {
              "kind": "sample",
              "title": "A sample",
              "description": "Every type.",
              "activity": true,
              "fields": {
                "name": { "type": "text", "min": 2, "max": 24, "pattern": "^[a-z]+$", "title": "Name", "help": "Lowercase." },
                "line": { "type": "template", "slots": ["answer"], "max": 40 },
                "key": { "type": "key", "required": false },
                "id": { "type": "id" },
                "count": { "type": "integer", "min": -5, "max": 5 },
                "on": { "type": "boolean" },
                "picture": { "type": "picture" },
                "recording": { "type": "recording" },
                "shape": { "type": "choice", "of": ["tap", "ask"] },
                "numbers": { "type": "list", "min": 1, "max": 3, "unique": true, "of": { "type": "integer" } },
                "items": { "type": "list", "unique": "id", "of": { "type": "object", "fields": { "id": { "type": "id" } } } },
                "say": { "type": "object", "exactlyOne": ["a", "b"], "fields": { "a": { "type": "text", "required": false }, "b": { "type": "text", "required": false } } },
                "byKey": { "type": "map", "min": 1, "max": 4, "keys": { "type": "key" }, "of": { "type": "text" } },
                "item": { "type": "ref", "to": "#items", "by": "id" },
                "thing": { "type": "ref", "to": "things#things", "embed": true, "keyAs": "kind", "pick": ["name"] },
                "activity": { "type": "document", "activity": true },
                "other": { "type": "document", "kinds": ["sample"] }
              }
            }
            """));

        var kind = Assert.Single(Assert.IsType<KindCatalog>(result.Catalog).Kinds).Value;
        Assert.Equal("sample", kind.Name);
        Assert.Equal("A sample", kind.Title);
        Assert.Equal("Every type.", kind.Description);
        Assert.True(kind.IsActivity);
        Assert.Null(kind.Singleton);
        var fields = kind.Body.Fields;
        var name = Assert.IsType<TextField>(fields["name"]);
        Assert.Equal((2, 24, "Name", "Lowercase.", true), (name.Min, name.Max, name.Title, name.Help, name.Required));
        Assert.True(name.Pattern!.IsMatch("cat"));
        Assert.False(name.Pattern.IsMatch("Cat"));
        Assert.Equal(["answer"], Assert.IsType<TemplateField>(fields["line"]).Slots);
        Assert.Equal(40, ((TemplateField)fields["line"]).Max);
        Assert.False(Assert.IsType<KeyField>(fields["key"]).Required);
        Assert.IsType<IdField>(fields["id"]);
        Assert.Equal((-5L, 5L), (((IntegerField)fields["count"]).Min, ((IntegerField)fields["count"]).Max));
        Assert.IsType<BooleanField>(fields["on"]);
        Assert.IsType<PictureField>(fields["picture"]);
        Assert.IsType<RecordingField>(fields["recording"]);
        Assert.Equal(["tap", "ask"], Assert.IsType<ChoiceField>(fields["shape"]).Of);
        var numbers = Assert.IsType<ListField>(fields["numbers"]);
        Assert.Equal((1, 3, true, (string?)null), (numbers.Min, numbers.Max, numbers.Unique, numbers.UniqueBy));
        Assert.IsType<IntegerField>(numbers.Of);
        Assert.Equal("id", ((ListField)fields["items"]).UniqueBy);
        Assert.Equal(["a", "b"], Assert.IsType<ObjectField>(fields["say"]).ExactlyOne);
        var map = Assert.IsType<MapField>(fields["byKey"]);
        Assert.Equal((1, 4, false), (map.Min, map.Max, map.Complete));
        Assert.IsType<KeyField>(map.Keys);
        var item = Assert.IsType<RefField>(fields["item"]);
        Assert.Equal(((string?)null, "items", "id", false), (item.Document, item.Path, item.By, item.Embed));
        var thing = Assert.IsType<RefField>(fields["thing"]);
        Assert.Equal(("things", "things", true, "kind"), (thing.Document, thing.Path, thing.Embed, thing.KeyAs));
        Assert.Equal(["name"], thing.Pick);
        Assert.True(Assert.IsType<DocumentField>(fields["activity"]).Activity);
        Assert.Equal(["sample"], ((DocumentField)fields["other"]).Kinds);
    }

    [Fact]
    public void Given_fields_with_no_options_When_read_Then_the_defaults_of_the_readme_apply()
    {
        var kind = ReadOne("""
            {
              "kind": "plain",
              "fields": {
                "text": { "type": "text" },
                "line": { "type": "template" },
                "count": { "type": "integer" },
                "items": { "type": "list", "of": { "type": "key" } },
                "byKey": { "type": "map", "keys": { "type": "key" }, "of": { "type": "key" } }
              }
            }
            """);

        var text = (TextField)kind.Body.Fields["text"];
        Assert.Equal((1, 80, true), (text.Min, text.Max, text.Required));
        Assert.Null(text.Pattern);
        Assert.Equal(80, ((TemplateField)kind.Body.Fields["line"]).Max);
        Assert.Empty(((TemplateField)kind.Body.Fields["line"]).Slots);
        Assert.Equal((0L, 1000L), (((IntegerField)kind.Body.Fields["count"]).Min, ((IntegerField)kind.Body.Fields["count"]).Max));
        var items = (ListField)kind.Body.Fields["items"];
        Assert.Equal((0, 200, false, (string?)null), (items.Min, items.Max, items.Unique, items.UniqueBy));
        var map = (MapField)kind.Body.Fields["byKey"];
        Assert.Equal((0, 200, false), (map.Min, map.Max, map.Complete));
        Assert.False(kind.IsActivity);
        Assert.Empty(kind.Rules);
    }

    [Fact]
    public void Given_a_use_of_a_shared_definition_When_read_Then_the_definition_is_used_with_the_fields_set_beside_it()
    {
        var kind = ReadOne(
            """
            {
              "kind": "plain",
              "fields": {
                "praise": { "use": "line", "required": false, "title": "Praise", "help": "Said after." },
                "hint": { "use": "line" }
              }
            }
            """,
            """{ "definitions": { "line": { "type": "object", "title": "A line", "fields": { "text": { "type": "text" } } } } }""");

        var praise = Assert.IsType<ObjectField>(kind.Body.Fields["praise"]);
        Assert.Equal((false, "Praise", "Said after."), (praise.Required, praise.Title, praise.Help));
        Assert.IsType<TextField>(praise.Fields["text"]);
        var hint = Assert.IsType<ObjectField>(kind.Body.Fields["hint"]);
        Assert.Equal((true, "A line"), (hint.Required, hint.Title));
    }

    [Fact]
    public void Given_a_kind_definition_of_the_same_name_as_a_shared_one_When_used_Then_the_kinds_own_wins()
    {
        var kind = ReadOne(
            """
            {
              "kind": "plain",
              "definitions": { "line": { "type": "text", "max": 10 } },
              "fields": { "hint": { "use": "line" } }
            }
            """,
            """{ "definitions": { "line": { "type": "integer" } } }""");

        Assert.Equal(10, Assert.IsType<TextField>(kind.Body.Fields["hint"]).Max);
    }

    [Fact]
    public void Given_a_kind_When_read_Then_its_source_holds_the_file_with_the_shared_definitions_it_uses_merged_in()
    {
        var result = Read(
            [("plain", """
                {
                  "kind": "plain",
                  "definitions": { "mine": { "type": "key" } },
                  "fields": { "hint": { "use": "line" }, "key": { "use": "mine" } }
                }
                """)],
            """{ "definitions": { "line": { "type": "object", "fields": { "text": { "use": "words" } } }, "words": { "type": "text" }, "unused": { "type": "id" } } }""");

        var catalog = Assert.IsType<KindCatalog>(result.Catalog);
        var source = catalog.Kinds["plain"].Source;
        Assert.Equal("plain", source.GetProperty("kind").GetString());
        var definitions = source.GetProperty("definitions").EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal);
        Assert.Equal(["line", "mine", "words"], definitions);
        Assert.Equal(JsonValueKind.Object, source.GetProperty("fields").ValueKind);
        Assert.Equal(["line", "unused", "words"], catalog.Definitions.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Given_a_singleton_kind_When_read_Then_its_singleton_and_rules_are_kept()
    {
        var kind = ReadOne("""
            {
              "kind": "plain",
              "singleton": "lexicon",
              "fields": { "a": { "type": "integer" }, "b": { "type": "integer" } },
              "rules": [{ "rule": "test-rule", "ok": true }]
            }
            """);

        Assert.Equal("lexicon", kind.Singleton);
        var rule = Assert.Single(kind.Rules);
        Assert.Equal("test-rule", rule.Rule);
        Assert.True(rule.Options.GetProperty("ok").GetBoolean());
        Assert.False(rule.Options.TryGetProperty("rule", out _));
    }

    [Fact]
    public void Given_a_kind_When_a_field_is_found_by_path_Then_objects_lists_and_maps_are_followed()
    {
        var kind = ReadOne("""
            {
              "kind": "plain",
              "fields": {
                "rounds": { "type": "object", "fields": { "fewest": { "type": "integer" } } },
                "sets": { "type": "list", "of": { "type": "object", "fields": { "target": { "type": "key" } } } },
                "byKey": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "word": { "type": "text" } } } }
              }
            }
            """);

        Assert.IsType<IntegerField>(kind.FieldAt("rounds.fewest"));
        Assert.IsType<KeyField>(kind.FieldAt("sets[*].target"));
        Assert.IsType<TextField>(kind.FieldAt("byKey[*].word"));
        Assert.IsType<ListField>(kind.FieldAt("sets"));
        Assert.Null(kind.FieldAt("sets.target"));
        Assert.Null(kind.FieldAt("rounds[*]"));
        Assert.Null(kind.FieldAt("missing"));
        Assert.Null(kind.FieldAt(""));
    }

    [Fact]
    public void Given_a_rules_path_When_read_against_a_kind_and_a_body_Then_a_list_stands_for_each_item_and_star_for_each_map_value()
    {
        var kind = ReadOne("""
            {
              "kind": "plain",
              "fields": {
                "themes": { "type": "list", "of": { "type": "object", "fields": { "words": { "type": "list", "of": { "type": "key" } } } } },
                "byKey": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "word": { "type": "text" } } } }
              }
            }
            """);
        var body = JsonDocument.Parse("""{ "themes": [{ "words": ["a", "b"] }, { "words": ["c"] }], "byKey": { "x": { "word": "X" }, "y": { "word": "Y" } } }""").RootElement;

        Assert.IsType<KeyField>(RulePath.FieldAt(kind, "themes.words"));
        Assert.IsType<TextField>(RulePath.FieldAt(kind, "byKey[*].word"));
        Assert.Null(RulePath.FieldAt(kind, "byKey.word"));
        Assert.Equal(
            [("themes[0].words[0]", "a"), ("themes[0].words[1]", "b"), ("themes[1].words[0]", "c")],
            RuleContext.Read(body, "themes.words").Select(value => (value.Path, value.Value.GetString())));
        Assert.Equal(
            [("byKey.x.word", "X"), ("byKey.y.word", "Y")],
            RuleContext.Read(body, "byKey[*].word").Select(value => (value.Path, value.Value.GetString())));
        Assert.Empty(RuleContext.Read(body, "missing.words"));
    }

    public static TheoryData<string, string, string> KindsThatAreNotWellFormed() => new()
    {
        { """{ "kind": "other", "fields": {} }""", "", "file" },
        { """{ "kind": "plain" }""", "fields", "fields" },
        { """{ "kind": "plain", "fields": {}, "colour": "red" }""", "colour", "property" },
        { """{ "kind": "plain", "fields": {}, "activity": "yes" }""", "activity", "true or false" },
        { """{ "kind": "plain", "fields": {}, "singleton": "Not An Id" }""", "singleton", "id" },
        { """{ "kind": "plain", "fields": [] }""", "fields", "object" },
        { """{ "kind": "plain", "fields": { "a": { "type": "colour" } } }""", "fields.a.type", "type" },
        { """{ "kind": "plain", "fields": { "a": {} } }""", "fields.a", "type" },
        { """{ "kind": "plain", "fields": { "a": "text" } }""", "fields.a", "object" },
        { """{ "kind": "plain", "fields": { "Bad name": { "type": "text" } } }""", "fields[\"Bad name\"]", "name" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "colour": "red" } } }""", "fields.a.colour", "option" },
        { """{ "kind": "plain", "fields": { "a": { "type": "key", "max": 3 } } }""", "fields.a.max", "option" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "required": "no" } } }""", "fields.a.required", "true or false" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "title": 3 } } }""", "fields.a.title", "text" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "max": 81 } } }""", "fields.a.max", "80" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "min": 0 } } }""", "fields.a.min", "1" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "min": 5, "max": 4 } } }""", "fields.a.min", "max" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "max": 2.5 } } }""", "fields.a.max", "whole number" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "pattern": "(" } } }""", "fields.a.pattern", "regular expression" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "pattern": "^(a)\\1$" } } }""", "fields.a.pattern", "regular expression" },
        { """{ "kind": "plain", "fields": { "a": { "type": "text", "pattern": "^(?=a)a$" } } }""", "fields.a.pattern", "regular expression" },
        { """{ "kind": "plain", "fields": { "a": { "type": "template", "max": 100 } } }""", "fields.a.max", "80" },
        { """{ "kind": "plain", "fields": { "a": { "type": "template", "slots": ["Answer"] } } }""", "fields.a.slots[0]", "slot" },
        { """{ "kind": "plain", "fields": { "a": { "type": "template", "slots": ["a", "a"] } } }""", "fields.a.slots[1]", "twice" },
        { """{ "kind": "plain", "fields": { "a": { "type": "integer", "min": 5, "max": 1 } } }""", "fields.a.min", "max" },
        { """{ "kind": "plain", "fields": { "a": { "type": "integer", "min": "1" } } }""", "fields.a.min", "whole number" },
        { """{ "kind": "plain", "fields": { "a": { "type": "choice" } } }""", "fields.a.of", "needs" },
        { """{ "kind": "plain", "fields": { "a": { "type": "choice", "of": [] } } }""", "fields.a.of", "at least one" },
        { """{ "kind": "plain", "fields": { "a": { "type": "choice", "of": ["a", "a"] } } }""", "fields.a.of[1]", "twice" },
        { """{ "kind": "plain", "fields": { "a": { "type": "choice", "of": ["<b>"] } } }""", "fields.a.of[0]", "text" },
        { """{ "kind": "plain", "fields": { "a": { "type": "list" } } }""", "fields.a.of", "needs" },
        { """{ "kind": "plain", "fields": { "a": { "type": "list", "of": { "type": "key" }, "min": -1 } } }""", "fields.a.min", "0" },
        { """{ "kind": "plain", "fields": { "a": { "type": "list", "of": { "type": "key" }, "max": 5000 } } }""", "fields.a.max", "1000" },
        { """{ "kind": "plain", "fields": { "a": { "type": "list", "of": { "type": "key" }, "unique": "id" } } }""", "fields.a.unique", "field of" },
        { """{ "kind": "plain", "fields": { "a": { "type": "list", "of": { "type": "key" }, "unique": 1 } } }""", "fields.a.unique", "true, false" },
        { """{ "kind": "plain", "fields": { "a": { "type": "object" } } }""", "fields.a.fields", "needs" },
        { """{ "kind": "plain", "fields": { "a": { "type": "object", "fields": {} } } }""", "fields.a.fields", "at least one" },
        { """{ "kind": "plain", "fields": { "a": { "type": "object", "fields": { "b": { "type": "key", "required": false } }, "exactlyOne": ["b", "c"] } } }""", "fields.a.exactlyOne[1]", "field of" },
        { """{ "kind": "plain", "fields": { "a": { "type": "object", "fields": { "b": { "type": "key" }, "c": { "type": "key", "required": false } }, "exactlyOne": ["b", "c"] } } }""", "fields.a.exactlyOne[0]", "required" },
        { """{ "kind": "plain", "fields": { "a": { "type": "object", "fields": { "b": { "type": "key", "required": false } }, "exactlyOne": ["b"] } } }""", "fields.a.exactlyOne", "two" },
        { """{ "kind": "plain", "fields": { "a": { "type": "map", "of": { "type": "key" } } } }""", "fields.a.keys", "needs" },
        { """{ "kind": "plain", "fields": { "a": { "type": "map", "keys": { "type": "key" } } } }""", "fields.a.of", "needs" },
        { """{ "kind": "plain", "fields": { "a": { "type": "map", "keys": { "type": "boolean" }, "of": { "type": "key" } } } }""", "fields.a.keys", "text, key, id, choice, integer or ref" },
        { """{ "kind": "plain", "fields": { "a": { "type": "map", "keys": { "type": "key" }, "of": { "type": "key" }, "complete": true } } }""", "fields.a.complete", "ref" },
        { """{ "kind": "plain", "fields": { "a": { "type": "map", "keys": { "type": "ref", "to": "things#things", "embed": true }, "of": { "type": "key" } } } }""", "fields.a.keys.embed", "key" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref" } } }""", "fields.a.to", "needs" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things" } } }""", "fields.a.to", "#" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "Things#things" } } }""", "fields.a.to", "#" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#" } } }""", "fields.a.to", "#" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#a..b" } } }""", "fields.a.to", "#" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#a#b" } } }""", "fields.a.to", "#" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#things", "keyAs": "kind" } } }""", "fields.a.keyAs", "embed" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#things", "pick": ["name"] } } }""", "fields.a.pick", "embed" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#things", "embed": true, "pick": [] } } }""", "fields.a.pick", "at least one" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#things", "embed": true, "pick": ["name", "name"] } } }""", "fields.a.pick[1]", "twice" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#missing" } } }""", "fields.a.to", "map or a list" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b" }, "b": { "type": "key" } } }""", "fields.a.to", "map or a list" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b" }, "b": { "type": "list", "of": { "type": "key" } } } }""", "fields.a.to", "map or a list" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b" }, "b": { "type": "list", "of": { "type": "object", "fields": { "id": { "type": "id" } } } } } }""", "fields.a.by", "needs" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b", "by": "name" }, "b": { "type": "list", "of": { "type": "object", "fields": { "id": { "type": "id" } } } } } }""", "fields.a.by", "field of" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b", "by": "id" }, "b": { "type": "map", "keys": { "type": "key" }, "of": { "type": "key" } } } }""", "fields.a.by", "map" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b", "embed": true, "pick": ["name"] }, "b": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "id": { "type": "id" } } } } } }""", "fields.a.pick[0]", "field of" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b", "embed": true, "keyAs": "id" }, "b": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "id": { "type": "id" } } } } } }""", "fields.a.keyAs", "already" },
        { """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "#b", "embed": true, "keyAs": "id" }, "b": { "type": "map", "keys": { "type": "key" }, "of": { "type": "key" } } } }""", "fields.a.keyAs", "object" },
        { """{ "kind": "plain", "fields": { "a": { "type": "document", "kinds": ["nowhere"] } } }""", "fields.a.kinds[0]", "kind" },
        { """{ "kind": "plain", "fields": { "a": { "type": "document", "activity": 1 } } }""", "fields.a.activity", "true or false" },
        { """{ "kind": "plain", "fields": { "a": { "use": "nowhere" } } }""", "fields.a.use", "definition" },
        { """{ "kind": "plain", "fields": { "a": { "use": "b", "max": 3 } }, "definitions": { "b": { "type": "text" } } }""", "fields.a.max", "beside" },
        { """{ "kind": "plain", "fields": { "a": { "use": "b" } }, "definitions": { "b": { "use": "c" }, "c": { "use": "b" } } }""", "definitions.c.use", "circle" },
        { """{ "kind": "plain", "fields": { "a": { "use": "b" } }, "definitions": { "b": { "type": "list", "of": { "use": "b" } } } }""", "definitions.b.of.use", "circle" },
        { """{ "kind": "plain", "fields": { "a": { "type": "key" }, "a": { "type": "id" } } }""", "fields.a", "twice" },
        { """{ "kind": "plain", "fields": {}, "rules": [{ "rule": "nowhere" }] }""", "rules[0].rule", "rule" },
        { """{ "kind": "plain", "fields": {}, "rules": [{ "ok": true }] }""", "rules[0].rule", "needs" },
        { """{ "kind": "plain", "fields": {}, "rules": [{ "rule": "test-rule", "ok": false }] }""", "rules[0]", "test rule" },
        { """{ "kind": "plain", "fields": {}, "rules": {} }""", "rules", "list" },
        { "not json", "", "JSON" },
        { "[]", "", "object" },
    };

    [Theory]
    [MemberData(nameof(KindsThatAreNotWellFormed))]
    public void Given_a_kind_that_is_not_well_formed_When_read_Then_it_is_refused_naming_where_and_why(string json, string path, string said)
    {
        var result = Read(("plain", json));

        Assert.Null(result.Catalog);
        Assert.Contains(result.Problems, problem => problem.Kind == "plain" && problem.Path == path && problem.Message.Contains(said, StringComparison.OrdinalIgnoreCase));
        Assert.All(result.Problems, problem => Assert.EndsWith(".", problem.Message));
    }

    [Fact]
    public void Given_a_kind_file_whose_name_is_not_an_id_When_read_Then_it_is_refused()
    {
        var result = Read(("Not An Id", """{ "kind": "Not An Id", "fields": {} }"""));

        Assert.Null(result.Catalog);
        Assert.Contains(result.Problems, problem => problem.Path == "");
    }

    [Fact]
    public void Given_a_ref_to_a_singleton_documents_path_that_is_not_a_map_or_list_When_read_Then_it_is_refused()
    {
        var result = Read(
            ("things", """{ "kind": "things", "singleton": "things", "fields": { "name": { "type": "text" }, "things": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "name": { "type": "text" } } } } } }"""),
            ("plain", """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#name" }, "b": { "type": "ref", "to": "things#things", "embed": true, "pick": ["colour"] }, "c": { "type": "ref", "to": "things#missing" } } }"""));

        Assert.Null(result.Catalog);
        Assert.Contains(result.Problems, problem => problem is { Kind: "plain", Path: "fields.a.to" });
        Assert.Contains(result.Problems, problem => problem is { Kind: "plain", Path: "fields.b.pick[0]" });
        Assert.Contains(result.Problems, problem => problem is { Kind: "plain", Path: "fields.c.to" });
    }

    [Fact]
    public void Given_a_ref_to_a_singleton_documents_map_When_read_Then_it_passes_and_a_ref_to_any_other_document_waits_for_the_content_check()
    {
        var result = Read(
            ("things", """{ "kind": "things", "singleton": "things", "fields": { "things": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "name": { "type": "text" } } } } } }"""),
            ("plain", """{ "kind": "plain", "fields": { "a": { "type": "ref", "to": "things#things", "embed": true, "keyAs": "kind", "pick": ["name"] }, "b": { "type": "ref", "to": "count-the-toys#toys" } } }"""));

        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Given_two_kinds_with_the_same_singleton_When_read_Then_they_are_refused()
    {
        var result = Read(
            ("one", """{ "kind": "one", "singleton": "lexicon", "fields": {} }"""),
            ("two", """{ "kind": "two", "singleton": "lexicon", "fields": {} }"""));

        Assert.Null(result.Catalog);
        Assert.Contains(result.Problems, problem => problem is { Kind: "two", Path: "singleton" });
    }

    [Fact]
    public void Given_shared_definitions_that_are_not_well_formed_When_read_Then_they_are_refused_as_the_definitions()
    {
        var result = Read([("plain", """{ "kind": "plain", "fields": {} }""")], """{ "definitions": { "line": { "type": "colour" } } }""");

        Assert.Null(result.Catalog);
        Assert.Contains(result.Problems, problem => problem is { Kind: "definitions", Path: "definitions.line.type" });
    }

    [Theory]
    [InlineData("""{ "line": { "type": "text" } }""")]
    [InlineData("""{ "definitions": [] }""")]
    [InlineData("not json")]
    public void Given_a_definitions_file_that_is_not_well_formed_When_read_Then_it_is_refused(string json)
    {
        var result = Read([("plain", """{ "kind": "plain", "fields": {} }""")], json);

        Assert.Null(result.Catalog);
        Assert.Contains(result.Problems, problem => problem.Kind == "definitions");
    }

    [Fact]
    public void Given_a_pattern_that_would_backtrack_for_ever_When_matched_Then_it_answers_at_once()
    {
        var kind = ReadOne("""{ "kind": "plain", "fields": { "a": { "type": "text", "pattern": "^(a+)+$" } } }""");
        var pattern = ((TextField)kind.Body.Fields["a"]).Pattern!;

        Assert.False(pattern.IsMatch(new string('a', 79) + "!"));
        Assert.True(pattern.IsMatch(new string('a', 80)));
    }

    [Theory]
    [InlineData("[a-z]+", "cat", true)]
    [InlineData("[a-z]+", "cat!", false)]
    [InlineData("a|b", "ab", false)]
    [InlineData("^[a-z]+$", "cat", true)]
    public void Given_a_pattern_When_matched_Then_it_must_match_the_whole_text(string source, string text, bool matches)
    {
        var kind = ReadOne($$"""{ "kind": "plain", "fields": { "a": { "type": "text", "pattern": {{JsonSerializer.Serialize(source)}} } } }""");

        Assert.Equal(matches, ((TextField)kind.Body.Fields["a"]).Pattern!.IsMatch(text));
    }

    [Fact]
    public void Given_a_deeply_nested_kind_file_When_read_Then_it_is_refused_with_a_problem_not_an_exception()
    {
        var deep = string.Concat(Enumerable.Repeat("""{ "type": "list", "of": """, 200)) + """{ "type": "key" }""" + new string('}', 200);

        var result = Read(("plain", $$"""{ "kind": "plain", "fields": { "a": {{deep}} } }"""));

        Assert.Null(result.Catalog);
        Assert.NotEmpty(result.Problems);
    }

    [Theory]
    [InlineData("a)|(?:b")]
    [InlineData("^x)|(.*")]
    public void Given_a_pattern_that_closes_a_group_it_did_not_open_When_read_Then_the_kind_is_refused(string pattern)
    {
        var result = Read(("plain", $$"""{ "kind": "plain", "fields": { "a": { "type": "text", "pattern": {{JsonSerializer.Serialize(pattern)}} } } }"""));

        Assert.Null(result.Catalog);
        Assert.Contains(result.Problems, problem => problem.Path == "fields.a.pattern");
    }

    [Fact]
    public void Given_a_kind_that_defines_a_name_a_shared_definition_it_uses_also_uses_When_read_Then_the_kind_is_refused_naming_its_definition()
    {
        var result = Read(
            [("plain", """
                {
                  "kind": "plain",
                  "definitions": { "inner": { "type": "integer" } },
                  "fields": { "a": { "use": "outer" }, "b": { "use": "inner" } }
                }
                """)],
            """{ "definitions": { "outer": { "type": "list", "of": { "use": "inner" } }, "inner": { "type": "text" } } }""");

        Assert.Null(result.Catalog);
        Assert.Equal(("plain", "definitions.inner"), (Assert.Single(result.Problems).Kind, result.Problems[0].Path));
    }

    [Theory]
    [InlineData("""{ "type": "object", "fields": { "x": { "type": "text" } } }""")]
    [InlineData("""{ "type": "id", "required": false }""")]
    [InlineData("""{ "type": "boolean" }""")]
    [InlineData("""{ "type": "picture" }""")]
    public void Given_a_ref_to_a_list_by_a_field_that_cannot_be_a_key_When_read_Then_the_kind_is_refused(string byField)
    {
        var result = Read(("plain", $$"""
            {
              "kind": "plain",
              "fields": {
                "l": { "type": "list", "of": { "type": "object", "fields": { "o": {{byField}} } } },
                "r": { "type": "ref", "to": "#l", "by": "o" }
              }
            }
            """));

        Assert.Equal("fields.r.by", Assert.Single(result.Problems).Path);
    }

    [Fact]
    public void Given_a_document_field_for_an_activity_that_names_a_kind_that_is_no_activity_When_read_Then_the_kind_is_refused()
    {
        var result = Read(("plain", """{ "kind": "plain", "fields": { "a": { "type": "document", "activity": true, "kinds": ["plain"] } } }"""));

        Assert.Equal("fields.a.kinds[0]", Assert.Single(result.Problems).Path);
    }

    [Theory]
    [InlineData("plain", "#m")]
    [InlineData("only", "only#m")]
    public void Given_a_map_whose_keys_refer_to_that_same_map_When_read_Then_the_kind_is_refused(string singleton, string to)
    {
        var result = Read(("plain", $$"""
            { "kind": "plain", "singleton": "{{singleton}}", "fields": { "m": { "type": "map", "keys": { "type": "ref", "to": "{{to}}" }, "of": { "type": "integer" } } } }
            """));

        Assert.Equal("fields.m.keys", Assert.Single(result.Problems).Path);
    }

    internal static KindCatalogResult Read(params (string Name, string Json)[] kinds) => Read(kinds, null);

    internal static KindCatalogResult Read((string Name, string Json)[] kinds, string? definitions) =>
        KindCatalog.Read(kinds.ToDictionary(kind => kind.Name, kind => kind.Json), definitions, TestRules.Library);

    private static ContentKind ReadOne(string json, string? definitions = null)
    {
        var result = Read([("plain", json)], definitions);
        Assert.Empty(result.Problems);
        return Assert.Single(result.Catalog!.Kinds).Value;
    }
}

/// <summary>A rule for tests: its one option, <c>ok</c>, must be true.</summary>
internal sealed class TestRule : IContentRule
{
    public string Name => "test-rule";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        if (!options.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.True)
        {
            yield return "The test rule needs ok to be true.";
        }
    }

    public IEnumerable<Documents.ContentProblem> Check(RuleContext context) => [];
}

internal static class TestRules
{
    public static RuleLibrary Library { get; } = new([new TestRule()]);
}
