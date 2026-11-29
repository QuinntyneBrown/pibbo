using System.Text.Json;

namespace Pibbo.Api.AcceptanceTests.Support;

public static class Json
{
    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    public static string[] Strings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString()!).ToArray();

    /// <summary>The 200 schema an operation of a published OpenAPI document names, with references followed.</summary>
    public static JsonElement SchemaOf(JsonElement openApi, string path, string status = "200", string method = "get")
    {
        var schema = openApi.GetProperty("paths").GetProperty(path).GetProperty(method)
            .GetProperty("responses").GetProperty(status)
            .GetProperty("content").GetProperty("application/json").GetProperty("schema");
        return Resolve(openApi, schema);
    }

    public static JsonElement Resolve(JsonElement openApi, JsonElement schema)
    {
        if (!schema.TryGetProperty("$ref", out var reference))
        {
            return schema;
        }

        var resolved = openApi;
        foreach (var part in reference.GetString()!.TrimStart('#', '/').Split('/'))
        {
            resolved = resolved.GetProperty(part);
        }

        return resolved;
    }

    /// <summary>The body has every required property, and no property the schema does not name.</summary>
    public static void AssertMatchesSchema(JsonElement schema, JsonElement body)
    {
        var named = schema.GetProperty("properties").EnumerateObject().Select(property => property.Name).ToHashSet();
        var required = schema.GetProperty("required").EnumerateArray().Select(name => name.GetString()!).ToArray();
        var present = body.EnumerateObject().Select(property => property.Name).ToArray();

        Assert.NotEmpty(required);
        Assert.All(required, name => Assert.Contains(name, present));
        Assert.All(present, name => Assert.Contains(name, named));
    }
}
