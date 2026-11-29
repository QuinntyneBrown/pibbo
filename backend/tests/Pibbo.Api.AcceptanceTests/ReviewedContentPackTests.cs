// Traces to: L2-042, L2-045
using System.Net;
using System.Runtime.CompilerServices;
using Pibbo.Api.AcceptanceTests.Support;

namespace Pibbo.Api.AcceptanceTests;

/// <summary>The one class that seeds the real reviewed pack, with the pictures and recordings the frontend bundles.</summary>
public sealed class ReviewedContentPackTests : IDisposable
{
    private static readonly string Repository = RepositoryRoot();
    private static readonly string Pack = Path.Combine(Repository, "backend", "content");
    private static readonly string Bundled = Path.Combine(Repository, "frontend", "projects", "pibbo", "public");

    private readonly PibboApiFactory _factory = new PibboApiFactory()
        .WithSetting("Content:Root", Pack)
        .WithSetting("Content:AssetsRoot", Bundled);

    public void Dispose() => _factory.Dispose();

    // L2-042 #8 Given an empty store, when the backend starts, then the reviewed content pack kept
    //    with the backend is checked and published as release 1.
    [Fact]
    public async Task Given_an_empty_store_When_the_backend_starts_with_the_reviewed_pack_Then_every_document_is_served_from_release_1()
    {
        var client = _factory.CreateHttpsClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        var manifest = await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"));
        Assert.Equal("1", manifest.GetProperty("contentVersion").GetString());
        var ids = Directory.EnumerateFiles(Path.Combine(Pack, "pack", "documents"), "*.json").Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(ids, manifest.GetProperty("documents").EnumerateArray().Select(document => document.GetProperty("id").GetString()).ToArray());
        foreach (var id in ids)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/documents/{id}")).StatusCode);
        }

        foreach (var activity in manifest.GetProperty("activities").EnumerateArray())
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/activities/{activity.GetProperty("id").GetString()}")).StatusCode);
        }
    }

    // L2-045 #2 Given every picture and recording the frontend bundles, when the reviewed content pack
    //    is published, then each is in the release under the same path.
    [Fact]
    [Trait("Category", "Critical")]
    public async Task Given_every_file_the_frontend_bundles_When_the_reviewed_pack_is_published_Then_each_is_in_the_release_under_the_same_path()
    {
        var client = _factory.CreateHttpsClient();

        var manifest = await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"));

        var released = manifest.GetProperty("assets").EnumerateArray().Select(asset => asset.GetProperty("path").GetString()!).ToHashSet(StringComparer.Ordinal);
        var bundled = new[] { "pictures", "recordings" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(Bundled, folder), "*", SearchOption.AllDirectories))
            .Select(file => "/" + Path.GetRelativePath(Bundled, file).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.NotEmpty(bundled);
        var missing = bundled.Where(path => !released.Contains(path)).ToArray();
        Assert.True(missing.Length == 0, $"Not in release 1: {string.Join(", ", missing)}");
        var first = bundled[0];
        Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(Bundled, first.TrimStart('/'))), await client.GetByteArrayAsync(first));
    }

    // L2-027 #6 Given an activity, when returned, then it carries ... the path of every picture and
    //    recording that content names (here: on the real pack, whose numbers carry dance beats).
    [Fact]
    public async Task Given_the_reviewed_pack_When_each_activity_and_document_is_returned_Then_every_number_it_serves_names_only_listed_recordings()
    {
        var client = _factory.CreateHttpsClient();
        var manifest = await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"));

        var paths = manifest.GetProperty("activities").EnumerateArray().Select(activity => $"/api/v1/activities/{activity.GetProperty("id").GetString()}")
            .Concat(manifest.GetProperty("documents").EnumerateArray().Select(document => $"/api/v1/documents/{document.GetProperty("id").GetString()}"));
        foreach (var path in paths)
        {
            var served = await Json.ReadAsync(await client.GetAsync(path));
            if (!served.TryGetProperty("numbers", out var numbers))
            {
                continue;
            }

            var recordings = Json.Strings(served.GetProperty("recordings"));
            foreach (var number in numbers.EnumerateObject())
            {
                foreach (var field in number.Value.EnumerateObject().Where(field => field.Name is "recording" or "beat"))
                {
                    Assert.True(recordings.Contains(field.Value.GetString()), $"{path}: numbers.{number.Name}.{field.Name} is not in recordings");
                }
            }
        }
    }

    private static string RepositoryRoot([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", ".."));
}
