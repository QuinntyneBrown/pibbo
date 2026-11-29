using System.Text.Json;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Tests;

/// <summary>Small kinds and documents written inline as JSON, read and checked as the service would.</summary>
internal static class Fixture
{
    public static readonly string[] Files = ["/pictures/cat.jpg", "/pictures/dog.jpg", "/recordings/cat.wav", "/recordings/dog.wav"];

    public static KindCatalog Catalog(params string[] kinds) => Catalog(RuleLibrary.Standard, kinds);

    public static KindCatalog Catalog(RuleLibrary rules, params string[] kinds)
    {
        var files = kinds.ToDictionary(kind => JsonDocument.Parse(kind).RootElement.GetProperty("kind").GetString()!, kind => kind);
        var result = KindCatalog.Read(files, null, rules);
        Assert.Empty(result.Problems);
        return result.Catalog!;
    }

    /// <summary>The problems of reading these kinds with the standard rules.</summary>
    public static IReadOnlyList<KindProblem> KindProblems(params string[] kinds)
    {
        var files = kinds.ToDictionary(kind => JsonDocument.Parse(kind).RootElement.GetProperty("kind").GetString()!, kind => kind);
        return KindCatalog.Read(files, null, RuleLibrary.Standard).Problems;
    }

    /// <summary>The lexicon's kind, as the content pack writes it, less what the rules do not read.</summary>
    public const string LexiconKind = """
        {
          "kind": "lexicon",
          "singleton": "lexicon",
          "fields": {
            "sounds": { "type": "map", "keys": { "type": "key" }, "of": { "type": "object", "fields": { "letters": { "type": "text", "pattern": "^[a-z]{1,3}$" } } } },
            "words": {
              "type": "map",
              "keys": { "type": "text", "pattern": "^[a-z]+$" },
              "of": {
                "type": "object",
                "fields": {
                  "sounds": { "type": "list", "required": false, "of": { "type": "ref", "to": "#sounds", "embed": true } },
                  "syllables": {
                    "type": "list",
                    "required": false,
                    "of": { "type": "object", "fields": { "letters": { "type": "text" }, "sounds": { "type": "list", "of": { "type": "ref", "to": "#sounds", "embed": true } } } }
                  },
                  "picture": { "type": "picture", "required": false },
                  "withoutE": { "type": "ref", "to": "#words", "embed": true, "keyAs": "word", "required": false }
                }
              }
            }
          },
          "rules": [{ "rule": "word-spelling" }]
        }
        """;

    /// <summary>The numbers' kind, as the content pack writes it.</summary>
    public const string NumbersKind = """
        {
          "kind": "numbers",
          "singleton": "numbers",
          "fields": {
            "numbers": {
              "type": "map",
              "keys": { "type": "integer", "min": 0, "max": 1000 },
              "of": { "type": "object", "fields": { "word": { "type": "text" }, "recording": { "type": "recording" }, "beat": { "type": "recording", "required": false } } }
            }
          }
        }
        """;

    /// <summary>A lexicon of a few sounds and words that pass word-spelling.</summary>
    public static ContentDocument Lexicon(string? words = null) => Document("lexicon", "lexicon", $$"""
        {
          "sounds": {
            "c": { "letters": "c" }, "a": { "letters": "a" }, "t": { "letters": "t" }, "p": { "letters": "p" },
            "a_e": { "letters": "a" }, "s": { "letters": "s" }, "u": { "letters": "u" }, "n": { "letters": "n" },
            "e": { "letters": "e" }, "sh": { "letters": "sh" }, "i": { "letters": "i" }, "m": { "letters": "m" }
          },
          "words": {{words ?? """
            {
              "cat": { "sounds": ["c", "a", "t"], "picture": "/pictures/cat.jpg" },
              "map": { "sounds": ["m", "a", "p"] },
              "cap": { "sounds": ["c", "a", "p"] },
              "cape": { "sounds": ["c", "a_e", "p"], "withoutE": "cap" },
              "ship": { "sounds": ["sh", "i", "p"] },
              "camp": { "sounds": ["c", "a", "m", "p"] },
              "sunset": {
                "sounds": ["s", "u", "n", "s", "e", "t"],
                "syllables": [{ "letters": "sun", "sounds": ["s", "u", "n"] }, { "letters": "set", "sounds": ["s", "e", "t"] }]
              },
              "mat": {}
            }
            """}}
        }
        """);

    /// <summary>A numbers document holding these numbers, each with its recording and, when asked, its beat.</summary>
    public static ContentDocument Numbers(IEnumerable<int> numbers, bool beats = false)
    {
        var beat = beats ? ", \"beat\": \"/recordings/dog.wav\"" : string.Empty;
        var entries = numbers.Select(number => $"\"{number}\": {{ \"word\": \"n\", \"recording\": \"/recordings/cat.wav\"{beat} }}");
        return Document("numbers", "numbers", $"{{ \"numbers\": {{ {string.Join(", ", entries)} }} }}");
    }

    public static ContentDocument Document(string id, string kind, string body) =>
        new(id, kind, JsonDocument.Parse(body, new JsonDocumentOptions { MaxDepth = 256 }).RootElement);

    public static ContentSet Set(params ContentDocument[] documents) => new(documents, Files);

    public static IReadOnlyList<ContentProblem> Check(KindCatalog kinds, params ContentDocument[] documents) =>
        new ContentChecker(kinds, RuleLibrary.Standard).Check(Set(documents));

    /// <summary>A kind named <c>sample</c> with one field, <c>a</c>, and a document of it whose <c>a</c> is the value.</summary>
    public static IReadOnlyList<ContentProblem> CheckOne(string field, string value) =>
        Check(Catalog($$"""{ "kind": "sample", "fields": { "a": {{field}} } }"""), Document("sample", "sample", $$"""{ "a": {{value}} }"""));
}
