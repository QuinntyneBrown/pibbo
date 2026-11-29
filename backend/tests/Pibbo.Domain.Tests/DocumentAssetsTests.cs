using Pibbo.Domain.Documents;
using static Pibbo.Domain.Tests.Fixture;

namespace Pibbo.Domain.Tests;

public sealed class DocumentAssetsTests
{
    private const string Kind = """
        {
          "kind": "sample",
          "fields": {
            "picture": { "type": "picture" },
            "lines": { "type": "list", "of": { "type": "object", "fields": { "text": { "type": "text" }, "recording": { "type": "recording" } } } },
            "words": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "recording": { "type": "recording", "required": false } } } },
            "note": { "type": "text", "required": false },
            "toy": { "type": "ref", "to": "things#things", "embed": true, "required": false }
          }
        }
        """;

    [Fact]
    public void Given_a_document_When_its_files_are_found_Then_every_picture_and_recording_of_its_own_body_is_listed_once_in_order()
    {
        var kind = Catalog(Kind).Find("sample")!;
        var document = Document("sample", "sample", """
            {
              "picture": "/pictures/dog.jpg",
              "lines": [{ "text": "Hi", "recording": "/recordings/dog.wav" }, { "text": "Hi", "recording": "/recordings/cat.wav" }],
              "words": { "cat": { "recording": "/recordings/cat.wav" }, "dog": {} },
              "note": "/recordings/not-a-file.wav",
              "toy": "teddy"
            }
            """);

        var files = DocumentAssets.Of(kind, document.Body);

        Assert.Equal(["/pictures/dog.jpg", "/recordings/cat.wav", "/recordings/dog.wav"], files);
    }

    [Fact]
    public void Given_a_body_whose_values_have_the_wrong_type_When_its_files_are_found_Then_they_are_skipped()
    {
        var kind = Catalog(Kind).Find("sample")!;
        var document = Document("sample", "sample", """{ "picture": 4, "lines": { "text": "x" }, "words": [] }""");

        Assert.Empty(DocumentAssets.Of(kind, document.Body));
    }
}
