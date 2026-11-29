using System.Text.Json;
using Pibbo.Domain.Documents;

namespace Pibbo.Domain.Tests;

public sealed class CanonicalJsonTests
{
    [Fact]
    public void Given_an_object_When_written_Then_its_keys_are_in_ordinal_order_with_no_white_space()
    {
        var written = CanonicalJson.Write(Json("""{ "b": 1, "a": { "z": true, "Z": null }, "A": [3, 1, 2] }"""));

        Assert.Equal("""{"A":[3,1,2],"a":{"Z":null,"z":true},"b":1}""", written);
    }

    [Theory]
    [InlineData("1.50")]
    [InlineData("1e3")]
    [InlineData("-0")]
    [InlineData("12345678901234567890")]
    public void Given_a_number_When_written_Then_it_is_written_as_it_was_sent(string number)
    {
        Assert.Equal($$"""{"n":{{number}}}""", CanonicalJson.Write(Json($$"""{ "n": {{number}} }""")));
    }

    [Fact]
    public void Given_two_bodies_that_differ_only_in_key_order_and_spacing_When_written_Then_they_are_the_same()
    {
        var one = Json("""{"text":"Let’s go","recording":"/recordings/go.wav"}""");
        var two = Json("""
            {
              "recording": "/recordings/go.wav",
              "text": "Let’s go"
            }
            """);

        Assert.Equal(CanonicalJson.Write(one), CanonicalJson.Write(two));
    }

    [Fact]
    public void Given_a_kind_and_a_body_When_written_Then_both_are_in_one_canonical_object()
    {
        Assert.Equal("""{"body":{"a":1},"kind":"things"}""", CanonicalJson.Write("things", Json("""{"a":1}""")));
    }

    [Fact]
    public void Given_a_document_When_its_etag_is_read_Then_it_is_strong_quoted_and_32_hex_characters()
    {
        var document = new ContentDocument("things", "things", Json("""{"a":1}"""));

        Assert.Matches("^\"[0-9a-f]{32}\"$", document.ETag);
    }

    [Fact]
    public void Given_two_documents_with_the_same_kind_and_body_written_differently_When_their_etags_are_read_Then_they_are_equal()
    {
        var one = new ContentDocument("one", "things", Json("""{"a":1,"b":[1,2]}"""));
        var two = new ContentDocument("two", "things", Json("""{ "b": [1, 2], "a": 1 }"""));

        Assert.Equal(one.ETag, two.ETag);
    }

    [Fact]
    public void Given_a_changed_body_or_kind_When_the_etag_is_read_Then_it_changes()
    {
        var document = new ContentDocument("things", "things", Json("""{"a":1}"""));

        Assert.NotEqual(document.ETag, (document with { Body = Json("""{"a":2}""") }).ETag);
        Assert.NotEqual(document.ETag, (document with { Kind = "numbers" }).ETag);
        Assert.NotEqual(document.ETag, new ContentDocument("things", "things", Json("""{"a":[1,2]}""")).ETag);
        Assert.NotEqual(
            new ContentDocument("x", "things", Json("""{"a":[1,2]}""")).ETag,
            new ContentDocument("x", "things", Json("""{"a":[2,1]}""")).ETag);
    }

    [Fact]
    public void Given_a_document_made_from_a_parsed_body_When_the_parse_is_disposed_Then_the_document_still_reads_its_body()
    {
        ContentDocument document;
        using (var parsed = JsonDocument.Parse("""{"a":1}"""))
        {
            document = new ContentDocument("things", "things", parsed.RootElement);
        }

        Assert.Equal(1, document.Body.GetProperty("a").GetInt32());
    }

    [Fact]
    public void Given_two_documents_with_the_same_id_kind_and_canonical_body_When_compared_Then_they_are_equal()
    {
        var one = new ContentDocument("things", "things", Json("""{"a":1,"b":2}"""));
        var two = new ContentDocument("things", "things", Json("""{"b":2,"a":1}"""));
        _ = one.ETag;

        Assert.Equal(one, two);
        Assert.Equal(one.GetHashCode(), two.GetHashCode());
        Assert.NotEqual(one, two with { Id = "other" });
    }

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();
    [Fact]
    public void Given_a_body_with_text_that_is_not_valid_unicode_When_its_etag_is_taken_Then_it_is_given_and_nothing_throws()
    {
        var one = new ContentDocument("a", "plain", Json("""{ "a": "\ud800" }"""));
        var two = new ContentDocument("a", "plain", Json("""{ "\ud800": 1 }"""));

        Assert.Matches("^\"[0-9a-f]{32}\"$", one.ETag);
        Assert.NotEqual(one.ETag, two.ETag);
        Assert.NotEqual(one, two);
        Assert.Equal(one, new ContentDocument("a", "plain", Json("""{ "a": "\ud800" }""")));
    }

    [Fact]
    public void Given_a_body_nested_far_deeper_than_a_writer_allows_When_its_etag_is_taken_Then_it_is_given_and_nothing_throws()
    {
        var deep = new string('[', 5000) + new string(']', 5000);
        var body = JsonDocument.Parse(deep, new JsonDocumentOptions { MaxDepth = 20_000 }).RootElement;

        var document = new ContentDocument("a", "plain", body);

        Assert.Matches("^\"[0-9a-f]{32}\"$", document.ETag);
        Assert.Equal(document.GetHashCode(), new ContentDocument("a", "plain", body).GetHashCode());
    }
}
