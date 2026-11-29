// Traces to: L2-042
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pibbo.Api.AcceptanceTests.Support;

namespace Pibbo.Api.AcceptanceTests;

public sealed class ContentReleasesTests : IDisposable
{
    private readonly FixedClock _clock = new(FixedClock.Noon);
    private readonly PibboApiFactory _factory;

    public ContentReleasesTests() =>
        _factory = new PibboApiFactory().WithServices(services => services.AddSingleton<TimeProvider>(_clock));

    public void Dispose() => _factory.Dispose();

    // #1 Given a draft that differs from the published release, when POST /api/v1/admin/releases is
    //    called, then a release with the next number is added, with who published it, when and their
    //    note, and it is served from then on without a restart.
    [Fact]
    [Trait("Category", "Critical")]
    public async Task Given_a_changed_draft_When_published_Then_the_next_release_is_added_and_served_at_once()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var client = _factory.CreateHttpsClient();
        var before = await client.GetAsync("/api/v1/content/manifest");
        await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello");
        _clock.Now = FixedClock.Noon.AddHours(2);

        var response = await admin.PublishAsync("A friendlier title.");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new Uri("/api/v1/admin/releases/2", UriKind.Relative), response.Headers.Location);
        var release = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/2"));
        Assert.Equal(2, release.GetProperty("number").GetInt32());
        Assert.Equal("editor-1", release.GetProperty("publishedBy").GetString());
        Assert.Equal(FixedClock.Noon.AddHours(2), release.GetProperty("publishedAt").GetDateTimeOffset());
        Assert.Equal("A friendlier title.", release.GetProperty("note").GetString());

        var manifest = await client.GetAsync("/api/v1/content/manifest");
        Assert.Equal("2", (await Json.ReadAsync(manifest)).GetProperty("contentVersion").GetString());
        Assert.NotEqual(before.Headers.ETag, manifest.Headers.ETag);
        Assert.Equal(release.GetProperty("eTag").GetString(), manifest.Headers.ETag!.Tag);
        var title = (await Json.ReadAsync(await client.GetAsync("/api/v1/documents/interface"))).GetProperty("content").GetProperty("home").GetProperty("title").GetString();
        Assert.Equal("Hello", title);
    }

    [Theory]
    [InlineData("<b>note</b>")]
    [InlineData(" padded")]
    public async Task Given_a_note_outside_the_text_rule_When_published_Then_400_and_no_release_is_added(string note)
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello");

        var response = await admin.PublishAsync(note);

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.True(problem.GetProperty("errors").TryGetProperty("note", out _));
        Assert.Equal("1", (await Json.ReadAsync(await _factory.CreateHttpsClient().GetAsync("/api/v1/content/manifest"))).GetProperty("contentVersion").GetString());
    }

    // #2 Given a release, when anything is published, restored, saved or uploaded afterwards, then
    //    that release still holds exactly what it held: its documents, and the bytes of its pictures and recordings.
    [Fact]
    public async Task Given_a_release_When_anything_happens_afterwards_Then_it_still_holds_exactly_what_it_held()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var first = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/1"));

        Assert.Equal(HttpStatusCode.OK, (await admin.UploadAsync("/pictures/words/cat.svg", SampleFiles.Svg())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PublishAsync()).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync("/api/v1/admin/releases/1/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.EditDocumentAsync("things", body => body["things"]!["teddy"]!["name"] = "bear")).StatusCode);

        var after = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/1"));
        Assert.Equal(first.GetRawText(), after.GetRawText());
        var second = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/2"));
        Assert.NotEqual(first.GetProperty("eTag").GetString(), second.GetProperty("eTag").GetString());
        Assert.NotEqual(first.GetProperty("assets").GetRawText(), second.GetProperty("assets").GetRawText());
        var cat = first.GetProperty("assets").EnumerateArray().Single(asset => asset.GetProperty("path").GetString() == "/pictures/words/cat.svg");
        var blob = Path.Combine(_factory.BlobsRoot, cat.GetProperty("hash").GetString()![..2], cat.GetProperty("hash").GetString()!);
        Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(PibboApiFactory.FixtureContentRoot, "assets", "pictures", "words", "cat.svg")), await File.ReadAllBytesAsync(blob));
    }

    // #3 Given a draft equal to the published release, when published, then 409 is returned and no release is added.
    [Fact]
    public async Task Given_a_draft_equal_to_the_release_When_published_Then_409_and_no_release_is_added()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        await admin.UploadAsync("/pictures/words/unused.svg", SampleFiles.Svg());

        var response = await admin.PublishAsync();

        await ProblemAssert.IsProblemAsync(response, HttpStatusCode.Conflict);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/releases/2"), HttpStatusCode.NotFound);
    }

    // #4 Given a draft that no longer passes every check (the kinds changed, or a file is gone), when
    //    published, then 400 names each problem and the release before it stays served.
    [Fact]
    public async Task Given_a_draft_whose_file_is_gone_When_published_Then_400_names_it_and_the_release_stays_served()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var client = _factory.CreateHttpsClient();
        var before = await client.GetAsync("/api/v1/content/manifest");
        var uploaded = await Json.ReadAsync(await admin.UploadAsync("/pictures/count/teddy.svg", SampleFiles.Svg("<rect width=\"2\" height=\"2\" />")));
        var hash = uploaded.GetProperty("hash").GetString()!;
        File.Delete(Path.Combine(_factory.BlobsRoot, hash[..2], hash));

        var response = await admin.PublishAsync();

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Equal(["things:things.teddy.picture asset-missing"], AdminCalls.Problems(problem));
        Assert.Equal(before.Headers.ETag, (await client.GetAsync("/api/v1/content/manifest")).Headers.ETag);
    }

    // #5 Given an earlier release, when POST /api/v1/admin/releases/{number}/restore is called, then
    //    the draft becomes that release's documents and files; publishing it adds a new release.
    [Fact]
    public async Task Given_an_earlier_release_When_restored_and_published_Then_it_is_served_as_a_new_release()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var client = _factory.CreateHttpsClient();
        var original = await client.GetAsync("/api/v1/documents/interface");
        await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", System.Text.Json.Nodes.JsonNode.Parse("""
            { "numbers": [2], "roundsPerPlay": 2, "toys": ["duck"], "right": { "text": "Yes!", "say": [{ "slot": "answer" }] }, "hint": { "text": "Again.", "recording": "/recordings/count/yes.wav" } }
            """)!);
        await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello");
        Assert.Equal(HttpStatusCode.Created, (await admin.PublishAsync()).StatusCode);

        var restored = await admin.PostAsync("/api/v1/admin/releases/1/restore", null);

        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        var counts = await Json.ReadAsync(restored);
        Assert.Equal(8, counts.GetProperty("documents").GetInt32());
        Assert.Equal(25, counts.GetProperty("assets").GetInt32());
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/documents/count-the-ducks"), HttpStatusCode.NotFound);
        Assert.Equal("2", (await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"))).GetProperty("contentVersion").GetString());

        Assert.Equal(new Uri("/api/v1/admin/releases/3", UriKind.Relative), (await admin.PublishAsync("Back to 1.")).Headers.Location);
        var served = await client.GetAsync("/api/v1/documents/interface");
        Assert.Equal(original.Headers.ETag, served.Headers.ETag);
        await ProblemAssert.IsProblemAsync(await client.GetAsync("/api/v1/activities/count-the-ducks"), HttpStatusCode.NotFound);
        await ProblemAssert.IsProblemAsync(await admin.PostAsync("/api/v1/admin/releases/99/restore", null), HttpStatusCode.NotFound);
    }

    // #5 ... the draft becomes that release's documents and files: a file in the library that no
    //    document of that release names is not one of its files, so restoring keeps it.
    [Fact]
    public async Task Given_a_file_uploaded_and_never_published_When_a_release_is_restored_Then_it_is_still_in_the_library()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var unused = SampleFiles.Svg("<rect width=\"3\" height=\"3\" />");
        Assert.Equal(HttpStatusCode.Created, (await admin.UploadAsync("/pictures/words/unused.svg", unused)).StatusCode);
        var kept = await admin.GetByteArrayAsync("/api/v1/admin/assets/pictures/words/unused.svg");

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync("/api/v1/admin/releases/1/restore", null)).StatusCode);

        var after = await admin.GetAsync("/api/v1/admin/assets/pictures/words/unused.svg");
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        Assert.Equal(kept, await after.Content.ReadAsByteArrayAsync());
        var released = Files(await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/1")));
        var library = Files(await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/export")));
        var unusedFile = $"/pictures/words/unused.svg {Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(kept))}";
        Assert.Equal(released.Append(unusedFile).Order(StringComparer.Ordinal), library);
    }

    private static string[] Files(JsonElement holder) =>
        [.. holder.GetProperty("assets").EnumerateArray().Select(asset => $"{asset.GetProperty("path").GetString()} {asset.GetProperty("hash").GetString()}").Order(StringComparer.Ordinal)];

    // #6 Given the releases, when GET /api/v1/admin/releases is called, then they are listed newest
    //    first with number, who, when and note, a page at a time; GET /api/v1/admin/releases/{number}
    //    lists its documents and files.
    [Fact]
    public async Task Given_several_releases_When_listed_Then_they_come_newest_first_a_page_at_a_time()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        foreach (var title in new[] { "Two", "Three" })
        {
            await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = title);
            await admin.PublishAsync($"Release {title}.");
        }

        var first = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases?limit=2"));
        var second = await Json.ReadAsync(await admin.GetAsync($"/api/v1/admin/releases?limit=2&before={first.GetProperty("next").GetInt32()}"));

        Assert.Equal([3, 2], first.GetProperty("releases").EnumerateArray().Select(release => release.GetProperty("number").GetInt32()).ToArray());
        var newest = first.GetProperty("releases")[0];
        Assert.Equal("Release Three.", newest.GetProperty("note").GetString());
        Assert.Equal("editor-1", newest.GetProperty("publishedBy").GetString());
        Assert.Equal(8, newest.GetProperty("documents").GetInt32());
        Assert.Equal(25, newest.GetProperty("assets").GetInt32());
        Assert.Equal([1], second.GetProperty("releases").EnumerateArray().Select(release => release.GetProperty("number").GetInt32()).ToArray());
        Assert.False(second.TryGetProperty("next", out var next) && next.ValueKind != JsonValueKind.Null);
        Assert.Equal("content-pack", second.GetProperty("releases")[0].GetProperty("publishedBy").GetString());

        var release = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/1"));
        Assert.Equal(8, release.GetProperty("documents").GetArrayLength());
        Assert.Equal("catalogue", release.GetProperty("documents")[0].GetProperty("id").GetString());
        Assert.Equal(25, release.GetProperty("assets").GetArrayLength());
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/releases/99"), HttpStatusCode.NotFound);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/releases?limit=0"), HttpStatusCode.BadRequest);
    }

    // #7 Given two publishes at the same moment, when both finish, then each release holds one whole
    //    draft, and the numbers have no gap and no repeat.
    [Fact]
    public async Task Given_two_publishes_at_the_same_moment_When_both_finish_Then_the_numbers_have_no_gap_and_no_repeat()
    {
        using var factory = new PibboApiFactory().WithSqlite();
        var admin = factory.CreateAdminClient(AdminTokens.Editor());
        await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello");

        var answers = await Task.WhenAll(admin.PublishAsync("One."), admin.PublishAsync("Two."));

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        var listed = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases"));
        Assert.Equal([2, 1], listed.GetProperty("releases").EnumerateArray().Select(release => release.GetProperty("number").GetInt32()).ToArray());
        var second = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/2"));
        Assert.Equal(8, second.GetProperty("documents").GetArrayLength());
        Assert.Equal(25, second.GetProperty("assets").GetArrayLength());
    }
}
