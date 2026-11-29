using System.Globalization;
using System.Text.Json;
using Pibbo.Domain.Documents;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>The <c>numbers</c> document: every number Pibbo can say, by its decimal digits, with its recording and dance beat.</summary>
internal sealed class NumbersDocument(JsonElement numbers)
{
    public const string Id = "numbers";

    public static NumbersDocument? In(ContentSet set) =>
        set.Find(Id) is { Body: { ValueKind: JsonValueKind.Object } body }
        && body.TryGetProperty("numbers", out var numbers)
        && numbers.ValueKind == JsonValueKind.Object
            ? new NumbersDocument(numbers)
            : null;

    public bool TryGet(long number, out JsonElement entry) =>
        numbers.TryGetProperty(number.ToString(CultureInfo.InvariantCulture), out entry) && entry.ValueKind == JsonValueKind.Object;

    /// <summary>Whether the number has its recording, and its beat when one is needed.</summary>
    public bool IsRecorded(long number, bool beat) =>
        TryGet(number, out var entry)
        && HasText(entry, "recording")
        && (!beat || HasText(entry, "beat"));

    private static bool HasText(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String;
}
