using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Pibbo.Domain.Documents;

/// <summary>
/// One piece of content: an id kept for good, the kind that says what its body holds, and the
/// body. Its ETag depends on its kind and body only, so a document that did not change keeps it.
/// </summary>
public sealed record ContentDocument(string Id, string Kind, JsonElement Body)
{
    private string? _eTag;

    public string Kind
    {
        get;
        init
        {
            field = value;
            _eTag = null;
        }
    } = Kind;

    /// <summary>The body, held apart from whatever it was parsed from, so it outlives that.</summary>
    public JsonElement Body
    {
        get;
        init
        {
            field = value.Clone();
            _eTag = null;
        }
    } = Body.Clone();

    /// <summary>A strong, quoted ETag: the first 32 hex digits of the SHA-256 of the canonical kind and body.</summary>
    public string ETag => _eTag ??= ETagOf(Kind, Body);

    /// <summary>Two documents are equal when they have the same id, kind and canonical body.</summary>
    public bool Equals(ContentDocument? other) =>
        other is not null
        && string.Equals(Id, other.Id, StringComparison.Ordinal)
        && string.Equals(Kind, other.Kind, StringComparison.Ordinal)
        && string.Equals(ETag, other.ETag, StringComparison.Ordinal);

    public override int GetHashCode() => HashCode.Combine(Id, Kind, ETag);

    /// <summary>
    /// A body no check would pass (text that is not valid Unicode, or nested deeper than a writer
    /// goes) has no canonical form, so its ETag is taken over the text it was sent as: it still has
    /// one, and equality and hashing never throw.
    /// </summary>
    private static string ETagOf(string kind, JsonElement body)
    {
        string canonical;
        try
        {
            canonical = CanonicalJson.Write(kind, body);
        }
        catch (InvalidOperationException)
        {
            canonical = $"raw:{kind.Length}:{kind}:{body.GetRawText()}";
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return $"\"{Convert.ToHexStringLower(hash)[..32]}\"";
    }
}
