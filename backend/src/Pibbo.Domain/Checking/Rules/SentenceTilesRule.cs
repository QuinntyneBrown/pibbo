using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>
/// <c>sentence-tiles</c>: a sentence's text is its tiles joined by spaces; the first tile begins
/// with a capital and the last ends with a full stop; the tiles and the extra word are all
/// different; and the extra word is not in the sentence. A sentence's fields are named
/// <c>text</c>, <c>words</c> (its tiles) and <c>extra</c> unless the options name others; its text
/// is optional. A tile is a word, or an object whose <c>text</c> is the word as drawn.
/// </summary>
public sealed class SentenceTilesRule : IContentRule
{
    public string Name => "sentence-tiles";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "sentences", "text", "tiles", "extra").ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        var sentences = RuleOptions.FieldOf(kind, options, Name, "sentences", problems);
        if (sentences is null)
        {
            return problems;
        }

        if (sentences is not ObjectField sentence)
        {
            problems.Add("The sentences of sentence-tiles must name objects: a list of sentences.");
            return problems;
        }

        var (text, tiles, extra) = Names(options);
        if (sentence.Fields.GetValueOrDefault(tiles) is not ListField tileList
            || !RuleOptions.HoldsWords(tileList.Of)
            || !RuleOptions.HoldsWords(sentence.Fields.GetValueOrDefault(extra)))
        {
            problems.Add("Each sentence of sentence-tiles needs a list of tiles and an extra word.");
        }

        if (sentence.Fields.TryGetValue(text, out var textField) && textField is not TextField)
        {
            problems.Add("The text of a sentence of sentence-tiles must be text.");
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        var (text, tiles, extra) = Names(context.Options);
        foreach (var sentence in context.Read(context.Text("sentences")!))
        {
            if (sentence.Value.ValueKind != JsonValueKind.Object || !sentence.Value.TryGetProperty(tiles, out var tilesJson))
            {
                continue;
            }

            foreach (var problem in CheckSentence(context, sentence.Value, tilesJson, sentence.Path, text, tiles, extra))
            {
                yield return problem;
            }
        }
    }

    /// <summary>The word a tile says: <c>The</c> and <c>sit.</c> are <c>the</c> and <c>sit</c>.</summary>
    public static string WordOf(string tile)
    {
        var lower = tile.ToLowerInvariant();
        return lower.Length > 0 && lower[^1] is '.' or '!' or '?' ? lower[..^1] : lower;
    }

    private static IEnumerable<ContentProblem> CheckSentence(
        RuleContext context,
        JsonElement sentence,
        JsonElement tilesJson,
        string path,
        string text,
        string tiles,
        string extra)
    {
        var tilesPath = ContentPath.Field(path, tiles);
        var words = RuleOptions.Words(tilesJson, tilesPath).ToList();
        if (words.Count == 0)
        {
            yield break;
        }

        if (sentence.TryGetProperty(text, out var textJson)
            && RuleOptions.Word(textJson) is { } shown
            && shown != string.Join(' ', words.Select(word => word.Word)))
        {
            yield return context.Problem(ContentPath.Field(path, text), ContentCodes.RuleSentenceTiles, "A sentence's text must be its tiles joined by spaces.");
        }

        if (!char.IsUpper(words[0].Word, 0))
        {
            yield return context.Problem(words[0].Path, ContentCodes.RuleSentenceTiles, "A sentence's first tile must begin with a capital.");
        }

        if (!words[^1].Word.EndsWith('.'))
        {
            yield return context.Problem(words[^1].Path, ContentCodes.RuleSentenceTiles, "A sentence's last tile must end with a full stop.");
        }

        var all = words.ToList();
        if (sentence.TryGetProperty(extra, out var extraJson) && RuleOptions.Word(extraJson) is { } extraWord)
        {
            var extraPath = ContentPath.Field(path, extra);
            if (words.Any(word => WordOf(word.Word) == WordOf(extraWord)))
            {
                yield return context.Problem(extraPath, ContentCodes.RuleSentenceTiles, "The extra word must not be in the sentence.");
            }

            all.Add((extraPath, extraWord));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (tilePath, tile) in all)
        {
            if (!seen.Add(tile))
            {
                yield return context.Problem(tilePath, ContentCodes.RuleSentenceTiles, "A tile is in this sentence twice.");
            }
        }
    }

    private static (string Text, string Tiles, string Extra) Names(JsonElement options) => (
        RuleOptions.Name(options, "text", "text"),
        RuleOptions.Name(options, "tiles", "words"),
        RuleOptions.Name(options, "extra", "extra"));
}
