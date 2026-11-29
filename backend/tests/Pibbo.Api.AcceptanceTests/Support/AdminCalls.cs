using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pibbo.Api.AcceptanceTests.Support;

/// <summary>The calls an administration site makes, as a staff member with the content-editor role.</summary>
public static class AdminCalls
{
    /// <summary>A draft document's body, to change, and the ETag to send back as If-Match.</summary>
    public static async Task<(JsonObject Body, EntityTagHeaderValue ETag)> ReadDocumentAsync(this HttpClient admin, string id)
    {
        var response = await admin.GetAsync($"/api/v1/admin/documents/{id}");
        response.EnsureSuccessStatusCode();
        var document = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        return (document["body"]!.AsObject(), response.Headers.ETag!);
    }

    public static Task<HttpResponseMessage> PutDocumentAsync(this HttpClient admin, string id, string kind, JsonNode body, EntityTagHeaderValue? ifMatch = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/documents/{id}")
        {
            Content = JsonContent.Create(new JsonObject { ["kind"] = kind, ["body"] = body.DeepClone() }),
        };
        if (ifMatch is not null)
        {
            request.Headers.IfMatch.Add(ifMatch);
        }

        return admin.SendAsync(request);
    }

    public static Task<HttpResponseMessage> DeleteDocumentAsync(this HttpClient admin, string id, EntityTagHeaderValue? ifMatch = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/documents/{id}");
        if (ifMatch is not null)
        {
            request.Headers.IfMatch.Add(ifMatch);
        }

        return admin.SendAsync(request);
    }

    /// <summary>Reads a document, lets the caller change its body, and saves it with the ETag read.</summary>
    public static async Task<HttpResponseMessage> EditDocumentAsync(this HttpClient admin, string id, Action<JsonObject> edit)
    {
        var (body, eTag) = await admin.ReadDocumentAsync(id);
        edit(body);
        var kind = (await Json.ReadAsync(await admin.GetAsync($"/api/v1/admin/documents/{id}"))).GetProperty("kind").GetString()!;
        return await admin.PutDocumentAsync(id, kind, body, eTag);
    }

    public static Task<HttpResponseMessage> PublishAsync(this HttpClient admin, string? note = null) =>
        admin.PostAsJsonAsync("/api/v1/admin/releases", new { note });

    public static Task<HttpResponseMessage> UploadAsync(this HttpClient admin, string path, byte[] file) =>
        admin.PutAsync($"/api/v1/admin/assets{path}", new ByteArrayContent(file));

    /// <summary>The codes of the problems in a problem-details answer, as "document:path code".</summary>
    public static string[] Problems(JsonElement problem) =>
        problem.GetProperty("problems").EnumerateArray()
            .Select(found => $"{found.GetProperty("document").GetString()}:{found.GetProperty("path").GetString()} {found.GetProperty("code").GetString()}")
            .ToArray();
}
