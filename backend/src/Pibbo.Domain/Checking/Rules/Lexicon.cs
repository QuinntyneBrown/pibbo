using System.Text.Json;
using Pibbo.Domain.Documents;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>
/// The <c>lexicon</c> document as the word rules read it: each sound's letters, and each word's
/// sounds, syllables and word without its e. Anything not in that shape is left out.
/// </summary>
internal sealed class Lexicon
{
    public const string Id = "lexicon";

    private Lexicon(IReadOnlyDictionary<string, string> letters, IReadOnlyList<LexiconWord> words)
    {
        Letters = letters;
        Words = words;
        ByWord = words.GroupBy(word => word.Word, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
    }

    /// <summary>The letters of each sound, by the sound's key.</summary>
    public IReadOnlyDictionary<string, string> Letters { get; }

    /// <summary>The words in the order the lexicon holds them.</summary>
    public IReadOnlyList<LexiconWord> Words { get; }

    public IReadOnlyDictionary<string, LexiconWord> ByWord { get; }

    public static Lexicon? In(ContentSet set)
    {
        if (set.Find(Id) is not { Body: { ValueKind: JsonValueKind.Object } body })
        {
            return null;
        }

        var letters = new Dictionary<string, string>(StringComparer.Ordinal);
        if (body.TryGetProperty("sounds", out var sounds) && sounds.ValueKind == JsonValueKind.Object)
        {
            foreach (var sound in sounds.EnumerateObject())
            {
                if (sound.Value.ValueKind == JsonValueKind.Object
                    && sound.Value.TryGetProperty("letters", out var text)
                    && text.ValueKind == JsonValueKind.String)
                {
                    letters.TryAdd(sound.Name, text.GetString()!);
                }
            }
        }

        var words = new List<LexiconWord>();
        if (body.TryGetProperty("words", out var wordsJson) && wordsJson.ValueKind == JsonValueKind.Object)
        {
            foreach (var word in wordsJson.EnumerateObject())
            {
                if (word.Value.ValueKind == JsonValueKind.Object)
                {
                    words.Add(ReadWord(word.Name, word.Value));
                }
            }
        }

        return new Lexicon(letters, words);
    }

    /// <summary>The letters of these sounds, one after another; null when a sound is not in the lexicon.</summary>
    public string? Spell(IEnumerable<string> sounds)
    {
        var spelt = new System.Text.StringBuilder();
        foreach (var sound in sounds)
        {
            if (!Letters.TryGetValue(sound, out var letters))
            {
                return null;
            }

            spelt.Append(letters);
        }

        return spelt.ToString();
    }

    private static LexiconWord ReadWord(string word, JsonElement entry)
    {
        var sounds = entry.TryGetProperty("sounds", out var soundsJson) ? Strings(soundsJson) : null;
        List<LexiconSyllable>? syllables = null;
        if (entry.TryGetProperty("syllables", out var syllablesJson) && syllablesJson.ValueKind == JsonValueKind.Array)
        {
            syllables = [];
            foreach (var syllable in syllablesJson.EnumerateArray())
            {
                var letters = syllable.ValueKind == JsonValueKind.Object
                    && syllable.TryGetProperty("letters", out var lettersJson)
                    && lettersJson.ValueKind == JsonValueKind.String
                        ? lettersJson.GetString()!
                        : string.Empty;
                var syllableSounds = syllable.ValueKind == JsonValueKind.Object && syllable.TryGetProperty("sounds", out var each) ? Strings(each) : null;
                syllables.Add(new LexiconSyllable(letters, syllableSounds ?? []));
            }
        }

        var withoutE = entry.TryGetProperty("withoutE", out var withoutEJson) && withoutEJson.ValueKind == JsonValueKind.String
            ? withoutEJson.GetString()
            : null;
        return new LexiconWord(word, sounds, syllables, withoutE);
    }

    private static List<string>? Strings(JsonElement list) =>
        list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!).ToList()
            : null;
}

/// <summary>A word of the lexicon: its sounds' keys, its syllables, and the word without its e, each when it has them.</summary>
internal sealed record LexiconWord(string Word, IReadOnlyList<string>? Sounds, IReadOnlyList<LexiconSyllable>? Syllables, string? WithoutE);

/// <summary>A syllable of a word: its letters and its sounds' keys.</summary>
internal sealed record LexiconSyllable(string Letters, IReadOnlyList<string> Sounds);
