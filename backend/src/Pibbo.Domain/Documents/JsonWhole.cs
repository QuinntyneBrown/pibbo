using System.Text.Json;

namespace Pibbo.Domain.Documents;

/// <summary>A whole number as content writes it: a JSON number with no fraction or exponent that fits in a long.</summary>
internal static class JsonWhole
{
    public static bool TryRead(JsonElement value, out long number)
    {
        number = 0;
        if (value.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        var raw = value.GetRawText();
        return raw.AsSpan().IndexOfAny('.', 'e', 'E') < 0 && value.TryGetInt64(out number);
    }

    /// <summary>
    /// Whether the number is written <c>-0</c>: zero has one way to be written, as it does for an
    /// integer key, so the same content always has the same ETag.
    /// </summary>
    public static bool IsMinusZero(JsonElement value) => value.ValueKind == JsonValueKind.Number && value.GetRawText() == "-0";
}
