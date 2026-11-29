// Traces to: L2-027, L2-046
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pibbo.Api.AcceptanceTests.Support;

namespace Pibbo.Api.AcceptanceTests;

public sealed class PublishedContractTests : IDisposable
{
    private readonly PibboApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    // L2-027 #5 and L2-046 #1 (the backend's half) Given the published OpenAPI document, when the
    //    build runs, then it fails if the API has drifted from the document a client is generated from.
    //    To publish a deliberate change: PIBBO_UPDATE_OPENAPI=1 dotnet test
    [Theory]
    [InlineData("v1")]
    [InlineData("admin")]
    [Trait("Category", "Critical")]
    public async Task Given_a_published_OpenAPI_document_When_the_API_is_built_Then_it_has_not_drifted(string document)
    {
        var served = JsonNode.Parse(await _factory.CreateHttpsClient().GetStringAsync($"/openapi/{document}.json"))!
            .ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n";
        var published = PublishedDocumentPath(document);

        if (Environment.GetEnvironmentVariable("PIBBO_UPDATE_OPENAPI") == "1")
        {
            await File.WriteAllTextAsync(published, served);
        }

        Assert.True(File.Exists(published), $"The published document is missing: {published}");
        Assert.Equal((await File.ReadAllTextAsync(published)).ReplaceLineEndings("\n"), served.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task Given_the_published_OpenAPI_document_When_read_Then_it_offers_only_reads_and_names_each_operation()
    {
        var document = JsonDocument.Parse(await _factory.CreateHttpsClient().GetStringAsync("/openapi/v1.json")).RootElement;

        var operations = document.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(operation => (Method: operation.Name, Operation: operation.Value)))
            .ToArray();

        Assert.Equal(4, operations.Length);
        Assert.All(operations, operation => Assert.Equal("get", operation.Method));
        Assert.Equal(
            new[] { "getActivity", "getDocument", "getLesson", "getManifest" },
            operations.Select(operation => operation.Operation.GetProperty("operationId").GetString()!).Order());
    }

    [Fact]
    public async Task Given_the_admin_OpenAPI_document_When_read_Then_every_operation_needs_a_bearer_token()
    {
        var document = JsonDocument.Parse(await _factory.CreateHttpsClient().GetStringAsync("/openapi/admin.json")).RootElement;

        var paths = document.GetProperty("paths").EnumerateObject().ToArray();
        Assert.Equal(
            new[]
            {
                "/api/v1/admin/assets", "/api/v1/admin/assets/{folder}/{path}", "/api/v1/admin/changes", "/api/v1/admin/checks",
                "/api/v1/admin/documents", "/api/v1/admin/documents/{id}", "/api/v1/admin/export", "/api/v1/admin/kinds",
                "/api/v1/admin/kinds/{kind}", "/api/v1/admin/preview/activities/{id}", "/api/v1/admin/preview/documents/{id}",
                "/api/v1/admin/preview/lessons/{id}", "/api/v1/admin/preview/manifest", "/api/v1/admin/releases",
                "/api/v1/admin/releases/{number}", "/api/v1/admin/releases/{number}/restore",
            },
            paths.Select(path => path.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            new[]
            {
                "applyChanges", "checkChanges", "exportDraft", "getDraftAsset", "getDraftDocument", "getKind", "getRelease",
                "listAssets", "listDocuments", "listKinds", "listReleases", "previewActivity", "previewDocument", "previewLesson",
                "previewManifest", "publishRelease", "removeAsset", "removeDocument", "restoreRelease", "saveDocument", "uploadAsset",
            },
            paths.SelectMany(path => path.Value.EnumerateObject()).Select(operation => operation.Value.GetProperty("operationId").GetString()!).Order(StringComparer.Ordinal));
        Assert.Equal("bearer", document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString());
        Assert.True(document.GetProperty("security")[0].TryGetProperty("Bearer", out _));
    }

    private static string PublishedDocumentPath(string document, [CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "openapi", $"{document}.json"));
}
