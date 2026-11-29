using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pibbo.Domain.Documents;

namespace Pibbo.Application.Content;

/// <summary>The hashes that name files and tag what is served.</summary>
public static class ContentHash
{
    /// <summary>A file's hash: SHA-256 of its bytes, as 64 lowercase hex digits. It names its blob and is its ETag.</summary>
    public static string OfBytes(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <summary>A strong, quoted ETag of a representation: the first 32 hex digits of SHA-256 over its canonical JSON.</summary>
    public static string TagOf(JsonNode representation) =>
        TagOfText(CanonicalJson.Write(JsonSerializer.SerializeToElement(representation)));

    public static string TagOfText(string text) =>
        $"\"{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32]}\"";
}
