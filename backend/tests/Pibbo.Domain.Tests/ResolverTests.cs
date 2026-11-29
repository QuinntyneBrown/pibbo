using System.Text.Json;
using System.Text.Json.Nodes;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;
using Pibbo.Domain.Serving;
using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests;

public sealed class ResolverTests
{
    private const string ThingsKind = """
        {
          "kind": "things",
          "singleton": "things",
          "fields": {
            "things": {
              "type": "map",
              "keys": { "type": "key" },
              "of": { "type": "object", "fields": { "name": { "type": "text" }, "plural": { "type": "text", "required": false }, "picture": { "type": "picture" } } }
            }
          }
        }
        """;

    private const string CountingKind = """
        {
          "kind": "counting",
          "activity": true,
          "fields": {
            "numbers": { "type": "list", "of": { "type": "integer" } },
            "toys": { "type": "list", "of": { "type": "ref", "to": "things#things", "embed": true, "keyAs": "kind", "pick": ["name", "picture"] } },
            "favourite": { "type": "ref", "to": "things#things", "required": false },
            "words": { "type": "list", "required": false, "of": { "type": "ref", "to": "lexicon#words", "embed": true, "keyAs": "word" } },
            "note": { "type": "text", "required": false },
            "praise": { "type": "object", "required": false, "fields": { "text": { "type": "text" }, "recording": { "type": "recording" } } }
          },
          "rules": [{ "rule": "numbers-recorded", "from": 1, "to": { "field": "numbers", "plus": 1 } }]
        }
        """;

    private const string Things = """
        {
          "things": {
            "teddy": { "name": "teddy", "plural": "teddies", "picture": "/pictures/cat.jpg" },
            "duck": { "picture": "/pictures/dog.jpg", "name": "duck", "plural": "ducks" }
          }
        }
        """;

    private static readonly KindCatalog Kinds = Catalog(ThingsKind, CountingKind, LexiconKind, NumbersKind);

    private static ResolvedDocument Resolve(string body, params ContentDocument[] others)
    {
        var set = Set([Document("counting", "counting", body), Document("things", "things", Things), .. others]);
        return new ContentResolver(Kinds, RuleLibrary.Standard).Resolve(set, "counting")!;
    }

    [Fact]
    public void Given_embedded_references_with_key_as_and_pick_When_resolved_Then_each_is_the_entry_with_its_key_first_and_only_the_picked_fields()
    {
        var resolved = Resolve("""{ "numbers": [1], "toys": ["teddy", "duck"] }""");

        Assert.Equal(
            """[{"kind":"teddy","name":"teddy","picture":"/pictures/cat.jpg"},{"kind":"duck","picture":"/pictures/dog.jpg","name":"duck"}]""",
            resolved.Content["toys"]!.ToJsonString());
        Assert.Equal(("counting", "counting"), (resolved.Id, resolved.Kind));
    }

    [Fact]
    public void Given_a_reference_that_does_not_embed_When_resolved_Then_its_key_is_served_as_it_is()
    {
        var resolved = Resolve("""{ "numbers": [1], "toys": [], "favourite": "duck", "note": "Ducks quack." }""");

        Assert.Equal("duck", resolved.Content["favourite"]!.GetValue<string>());
        Assert.Equal("Ducks quack.", resolved.Content["note"]!.GetValue<string>());
    }

    [Fact]
    public void Given_an_embedded_entry_with_references_of_its_own_When_resolved_Then_they_are_filled_in_from_the_entrys_document_with_its_kinds_fields()
    {
        var resolved = Resolve("""{ "numbers": [1], "toys": [], "words": ["cape"] }""", Lexicon());

        var cape = resolved.Content["words"]![0]!.AsObject();
        Assert.Equal("cape", cape["word"]!.GetValue<string>());
        Assert.Equal("""[{"letters":"c"},{"letters":"a"},{"letters":"p"}]""", cape["sounds"]!.ToJsonString());
        Assert.Equal("""{"word":"cap","sounds":[{"letters":"c"},{"letters":"a"},{"letters":"p"}]}""", cape["withoutE"]!.ToJsonString());
    }

    [Fact]
    public void Given_a_document_When_resolved_Then_its_pictures_and_recordings_are_every_value_of_those_types_once_in_order()
    {
        var resolved = Resolve(
            """{ "numbers": [1], "toys": ["duck", "teddy", "duck"], "note": "/pictures/fake.jpg", "praise": { "text": "Yes!", "recording": "/recordings/dog.wav" } }""",
            Numbers([1, 2]));

        Assert.Equal(["/pictures/cat.jpg", "/pictures/dog.jpg"], resolved.Pictures);
        Assert.Equal(["/recordings/cat.wav", "/recordings/dog.wav"], resolved.Recordings);
    }

    [Fact]
    public void Given_a_picture_a_pick_leaves_out_When_resolved_Then_it_is_not_among_the_pictures()
    {
        var kinds = Catalog(ThingsKind, """
            {
              "kind": "counting",
              "fields": { "toys": { "type": "list", "of": { "type": "ref", "to": "things#things", "embed": true, "pick": ["name"] } } }
            }
            """);
        var set = Set(Document("counting", "counting", """{ "toys": ["teddy"] }"""), Document("things", "things", Things));

        var resolved = new ContentResolver(kinds, RuleLibrary.Standard).Resolve(set, "counting")!;

        Assert.Equal("""[{"name":"teddy"}]""", resolved.Content["toys"]!.ToJsonString());
        Assert.Empty(resolved.Pictures);
    }

    [Fact]
    public void Given_a_kind_whose_rules_say_numbers_When_resolved_Then_each_numbers_entry_is_served_with_its_recording()
    {
        var resolved = Resolve("""{ "numbers": [2], "toys": [] }""", Numbers([0, 1, 2, 3, 4], beats: true));

        Assert.Equal([1, 2, 3], resolved.Numbers.Keys);
        Assert.Equal("""{"word":"n","recording":"/recordings/cat.wav","beat":"/recordings/dog.wav"}""", resolved.Numbers[2].ToJsonString());
        Assert.Equal(["/recordings/cat.wav"], resolved.Recordings);
    }

    [Fact]
    public void Given_a_rule_that_needs_beats_When_resolved_Then_the_beats_are_among_the_recordings()
    {
        var kinds = Catalog(NumbersKind, """
            {
              "kind": "dance",
              "activity": true,
              "fields": { "last": { "type": "integer" } },
              "rules": [{ "rule": "numbers-recorded", "from": 1, "to": { "field": "last" }, "beat": true }]
            }
            """);
        var set = Set(Document("dance", "dance", """{ "last": 2 }"""), Numbers([1, 2], beats: true));

        var resolved = new ContentResolver(kinds, RuleLibrary.Standard).Resolve(set, "dance")!;

        Assert.Equal([1, 2], resolved.Numbers.Keys);
        Assert.Equal(["/recordings/cat.wav", "/recordings/dog.wav"], resolved.Recordings);
    }

    [Fact]
    public void Given_numbers_the_numbers_document_does_not_hold_When_resolved_Then_only_those_it_holds_are_served()
    {
        var resolved = Resolve("""{ "numbers": [2], "toys": [] }""", Numbers([1, 3]));

        Assert.Equal([1, 3], resolved.Numbers.Keys);
    }

    [Fact]
    public void Given_content_that_embeds_in_a_circle_When_resolved_Then_it_ends_and_leaves_the_key_where_the_circle_closes()
    {
        var lexicon = Lexicon("""{ "cape": { "withoutE": "cap" }, "cap": { "withoutE": "cape" } }""");

        var resolved = Resolve("""{ "numbers": [1], "toys": [], "words": ["cape"] }""", lexicon);

        Assert.Equal("""{"word":"cape","withoutE":{"word":"cap","withoutE":"cape"}}""", resolved.Content["words"]![0]!.ToJsonString());
    }

    [Fact]
    public void Given_a_reference_to_an_entry_that_is_not_there_When_resolved_Then_its_key_is_served_as_it_is()
    {
        var resolved = Resolve("""{ "numbers": [1], "toys": ["lion"] }""");

        Assert.Equal("""["lion"]""", resolved.Content["toys"]!.ToJsonString());
    }

    [Fact]
    public void Given_an_id_the_set_does_not_hold_When_resolved_Then_there_is_nothing()
    {
        Assert.Null(new ContentResolver(Kinds, RuleLibrary.Standard).Resolve(Set(), "counting"));
    }

    [Fact]
    public void Given_a_document_When_resolved_twice_Then_the_two_are_equal_and_independent()
    {
        var set = Set(Document("counting", "counting", """{ "numbers": [1], "toys": ["teddy"] }"""), Document("things", "things", Things));
        var resolver = new ContentResolver(Kinds, RuleLibrary.Standard);

        var first = resolver.Resolve(set, "counting")!;
        var second = resolver.Resolve(set, "counting")!;
        first.Content["toys"]!.AsArray().Clear();

        Assert.Equal("""[{"kind":"teddy","name":"teddy","picture":"/pictures/cat.jpg"}]""", second.Content["toys"]!.ToJsonString());
    }

    [Fact]
    public void Given_a_map_of_entries_and_a_reference_by_an_item_field_When_resolved_Then_both_are_filled_in()
    {
        var kinds = Catalog("""
            {
              "kind": "catalogue",
              "fields": {
                "groups": { "type": "list", "of": { "type": "object", "fields": { "id": { "type": "id" }, "name": { "type": "text" } } } },
                "byGroup": { "type": "map", "keys": { "type": "key" }, "of": { "type": "ref", "to": "#groups", "by": "id", "embed": true } }
              }
            }
            """);
        var set = Set(Document("catalogue", "catalogue", """{ "groups": [{ "id": "count", "name": "Count" }], "byGroup": { "first": "count" } }"""));

        var resolved = new ContentResolver(kinds, RuleLibrary.Standard).Resolve(set, "catalogue")!;

        Assert.Equal("""{"first":{"id":"count","name":"Count"}}""", resolved.Content["byGroup"]!.ToJsonString());
        Assert.Equal(JsonValueKind.Object, JsonSerializer.SerializeToElement(resolved.Content).ValueKind);
    }

    [Fact]
    public void Given_the_resolved_content_When_its_numbers_are_read_Then_they_are_copies_the_caller_cannot_use_to_change_the_set()
    {
        var numbers = Numbers([1, 2]);
        var resolved = Resolve("""{ "numbers": [1], "toys": [] }""", numbers);

        resolved.Numbers[1]["word"] = "changed";

        Assert.Equal("n", numbers.Body.GetProperty("numbers").GetProperty("1").GetProperty("word").GetString());
        Assert.IsType<JsonObject>(resolved.Numbers[2]);
    }
    private const string BigKind = """
        { "kind": "big", "singleton": "big", "fields": { "m": { "type": "map", "keys": { "type": "key" }, "of": { "type": "list", "max": 1000, "of": { "type": "integer" } } } } }
        """;

    private const string FanKind = """
        { "kind": "fan", "activity": true, "fields": { "l": { "type": "list", "max": 200, "of": { "type": "ref", "to": "big#m", "embed": true } } } }
        """;

    private static ContentSet FanSet(int references)
    {
        var big = Document("big", "big", $"{{ \"m\": {{ \"k\": [{string.Join(", ", Enumerable.Range(0, 900))}] }} }}");
        var fan = Document("fan", "fan", $"{{ \"l\": [{string.Join(", ", Enumerable.Repeat("\"k\"", references))}] }}");
        return Set(big, fan);
    }

    [Fact]
    public void Given_a_document_that_filled_in_would_hold_more_values_than_are_served_When_checked_Then_it_is_refused()
    {
        var kinds = Catalog(BigKind, FanKind);

        var problems = new ContentChecker(kinds, RuleLibrary.Standard).Check(FanSet(111));

        var problem = Assert.Single(problems);
        Assert.Equal(("fan", string.Empty, "type"), (problem.Document, problem.Path, problem.Code));
    }

    [Fact]
    public void Given_a_document_that_filled_in_holds_just_under_what_is_served_When_checked_and_resolved_Then_it_passes_and_every_reference_is_filled_in()
    {
        var kinds = Catalog(BigKind, FanKind);
        var set = FanSet(110);

        Assert.Empty(new ContentChecker(kinds, RuleLibrary.Standard).Check(set));
        var resolved = new ContentResolver(kinds, RuleLibrary.Standard).Resolve(set, "fan")!;

        Assert.All(resolved.Content["l"]!.AsArray(), item => Assert.Equal(900, item!.AsArray().Count));
    }

    [Fact]
    public void Given_entries_that_fan_out_into_each_other_When_checked_Then_the_document_is_refused_before_it_could_be_served_cut_short()
    {
        var kinds = Catalog("""
            {
              "kind": "tree",
              "fields": {
                "start": { "type": "ref", "to": "#m", "embed": true },
                "m": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "n": { "type": "list", "of": { "type": "ref", "to": "#m", "embed": true } } } } }
              }
            }
            """);
        var entries = Enumerable.Range(0, 15).Select(index => index == 14
            ? $"\"k{index}\": {{ \"n\": [] }}"
            : $"\"k{index}\": {{ \"n\": [\"k{index + 1}\", \"k{index + 1}\", \"k{index + 1}\"] }}");

        var problems = Check(kinds, Document("tree", "tree", $"{{ \"start\": \"k0\", \"m\": {{ {string.Join(", ", entries)} }} }}"));

        Assert.Equal((string.Empty, "type"), (Assert.Single(problems).Path, problems[0].Code));
    }

    [Fact]
    public void Given_a_body_beyond_what_a_check_allows_When_resolved_Then_there_is_nothing_to_serve()
    {
        var kinds = Catalog("""{ "kind": "plain", "fields": { "l": { "type": "list", "of": { "type": "integer" } } } }""");
        var set = Set(Document("plain", "plain", $"{{ \"l\": [{string.Join(", ", Enumerable.Range(0, 6000))}] }}"));

        Assert.Null(new ContentResolver(kinds, RuleLibrary.Standard).Resolve(set, "plain"));
    }
}
