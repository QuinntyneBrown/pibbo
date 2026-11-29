// Traces to: L2-043
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pibbo.Api.AcceptanceTests.Support;

namespace Pibbo.Api.AcceptanceTests;

public sealed class AssetLibraryTests : IDisposable
{
    private readonly FixedClock _clock = new(FixedClock.Noon);
    private readonly PibboApiFactory _factory;

    public AssetLibraryTests() =>
        _factory = new PibboApiFactory().WithServices(services => services.AddSingleton<TimeProvider>(_clock));

    public void Dispose() => _factory.Dispose();

    // #1 Given an allowed file, when PUT /api/v1/admin/assets/{folder}/{path} is called, then it is
    //    kept under its path with its hash, type, size, who uploaded it and when; 201 is returned for
    //    a new path and 200 for a replaced one.
    [Fact]
    [Trait("Category", "Critical")]
    public async Task Given_an_allowed_file_When_uploaded_Then_it_is_kept_with_its_hash_type_size_who_and_when()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var file = SampleFiles.Wav(100);

        var created = await admin.UploadAsync("/recordings/words/duck.wav", file);
        _clock.Now = FixedClock.Noon.AddMinutes(1);
        var replaced = await admin.UploadAsync("/recordings/words/duck.wav", SampleFiles.Wav(120));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var kept = await Json.ReadAsync(created);
        Assert.Equal("/recordings/words/duck.wav", kept.GetProperty("path").GetString());
        Assert.Equal(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(file)), kept.GetProperty("hash").GetString());
        Assert.Equal("audio/wav", kept.GetProperty("type").GetString());
        Assert.Equal(100, kept.GetProperty("size").GetInt64());
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);

        var listed = await ListedAsync(admin, "/recordings/words/duck.wav");
        Assert.Equal((await Json.ReadAsync(replaced)).GetProperty("hash").GetString(), listed.GetProperty("hash").GetString());
        Assert.Equal(120, listed.GetProperty("size").GetInt64());
        Assert.Equal("editor-1", listed.GetProperty("uploadedBy").GetString());
        Assert.Equal(FixedClock.Noon.AddMinutes(1), listed.GetProperty("uploadedAt").GetDateTimeOffset());
    }

    // #2 Given a file that has been uploaded and not published, when its public path is called, then
    //    what the published release holds at that path is served, or 404 when it holds nothing;
    //    GET /api/v1/admin/assets/{folder}/{path} serves the uploaded file to staff.
    [Fact]
    public async Task Given_a_file_uploaded_and_not_published_When_its_public_path_is_called_Then_the_release_answers_for_it()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var client = _factory.CreateHttpsClient();
        var published = await File.ReadAllBytesAsync(Path.Combine(PibboApiFactory.FixtureContentRoot, "assets", "recordings", "words", "cat.wav"));
        var uploaded = SampleFiles.Wav(77);
        await admin.UploadAsync("/recordings/words/cat.wav", uploaded);
        await admin.UploadAsync("/recordings/words/duck.wav", SampleFiles.Wav(66));

        Assert.Equal(published, await client.GetByteArrayAsync("/recordings/words/cat.wav"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/recordings/words/duck.wav")).StatusCode);
        var staff = await admin.GetAsync("/api/v1/admin/assets/recordings/words/cat.wav");
        Assert.Equal(uploaded, await staff.Content.ReadAsByteArrayAsync());
        Assert.Equal("audio/wav", staff.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/v1/admin/assets/recordings/words/lion.wav")).StatusCode);
    }

    // #3 Given a published picture or recording, when its public path is called, then its bytes are
    //    served with its content type and its hash as ETag, and a matching If-None-Match gets 304.
    [Fact]
    public async Task Given_a_published_picture_When_its_public_path_is_called_Then_it_is_served_with_its_hash_as_ETag()
    {
        var client = _factory.CreateHttpsClient();
        var manifest = await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"));
        var teddy = manifest.GetProperty("assets").EnumerateArray().Single(asset => asset.GetProperty("path").GetString() == "/pictures/count/teddy.svg");

        var response = await client.GetAsync("/pictures/count/teddy.svg");

        Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"\"{teddy.GetProperty("hash").GetString()}\"", response.Headers.ETag!.Tag);
        var again = new HttpRequestMessage(HttpMethod.Get, "/pictures/count/teddy.svg");
        again.Headers.IfNoneMatch.Add(response.Headers.ETag);
        Assert.Equal(HttpStatusCode.NotModified, (await client.SendAsync(again)).StatusCode);
    }

    // #4 Given a file the draft names, when DELETE /api/v1/admin/assets/{folder}/{path} is called,
    //    then 409 names the documents that use it and it is kept.
    [Fact]
    public async Task Given_a_file_the_draft_names_When_removed_Then_409_names_the_documents_that_use_it_and_it_is_kept()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        var response = await admin.DeleteAsync("/api/v1/admin/assets/pictures/count/teddy.svg");

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.Conflict);
        Assert.Equal(["things"], Json.Strings(problem.GetProperty("usedBy")));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/admin/assets/pictures/count/teddy.svg")).StatusCode);
    }

    [Fact]
    public async Task Given_a_file_no_document_names_When_removed_Then_204_and_it_is_gone_from_the_library()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        await admin.UploadAsync("/pictures/words/unused.svg", SampleFiles.Svg());

        var response = await admin.DeleteAsync("/api/v1/admin/assets/pictures/words/unused.svg");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/v1/admin/assets/pictures/words/unused.svg")).StatusCode);
        await ProblemAssert.IsProblemAsync(await admin.DeleteAsync("/api/v1/admin/assets/pictures/words/unused.svg"), HttpStatusCode.NotFound);
    }

    // #5 Given the library, when GET /api/v1/admin/assets is called, then each file is listed with
    //    path, type, size, hash, who, when and the documents that use it, by folder, a page at a time.
    [Fact]
    public async Task Given_the_library_When_listed_by_folder_Then_it_comes_a_page_at_a_time_with_the_documents_that_use_each_file()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        var first = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/assets?folder=pictures&limit=3"));
        var second = await Json.ReadAsync(await admin.GetAsync($"/api/v1/admin/assets?folder=pictures&limit=3&after={first.GetProperty("next").GetString()}"));

        Assert.Equal(
            ["/pictures/count/duck.svg", "/pictures/count/teddy.svg", "/pictures/words/cat.svg"],
            first.GetProperty("assets").EnumerateArray().Select(asset => asset.GetProperty("path").GetString()!).ToArray());
        Assert.Equal(["/pictures/words/dog.svg"], second.GetProperty("assets").EnumerateArray().Select(asset => asset.GetProperty("path").GetString()!).ToArray());
        Assert.False(second.TryGetProperty("next", out var next) && next.ValueKind != JsonValueKind.Null);
        var cat = first.GetProperty("assets")[2];
        Assert.Equal(["lexicon"], Json.Strings(cat.GetProperty("usedBy")));
        Assert.Equal("image/svg+xml", cat.GetProperty("type").GetString());
        Assert.Equal(60, cat.GetProperty("size").GetInt64());
        Assert.Equal("content-pack", cat.GetProperty("uploadedBy").GetString());
        Assert.Matches("^[0-9a-f]{64}$", cat.GetProperty("hash").GetString());
        Assert.Equal(JsonValueKind.String, cat.GetProperty("uploadedAt").ValueKind);

        var numbers = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/assets?folder=recordings/numbers"));
        Assert.Equal(5, numbers.GetProperty("assets").GetArrayLength());
        Assert.Equal(25, (await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/assets"))).GetProperty("assets").GetArrayLength());
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/assets?limit=201"), HttpStatusCode.BadRequest);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/assets?folder=../etc"), HttpStatusCode.BadRequest);
    }

    // #6 Given a path whose file is replaced after a release, when an earlier release is restored and
    //    published, then the bytes that release held are served again.
    [Fact]
    public async Task Given_a_file_replaced_after_a_release_When_that_release_is_restored_and_published_Then_its_bytes_are_served_again()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var client = _factory.CreateHttpsClient();
        var original = await client.GetByteArrayAsync("/recordings/words/cat.wav");
        await admin.UploadAsync("/recordings/words/cat.wav", SampleFiles.Wav(90));
        Assert.Equal(HttpStatusCode.Created, (await admin.PublishAsync("New cat.")).StatusCode);
        Assert.Equal(90, (await client.GetByteArrayAsync("/recordings/words/cat.wav")).Length);

        await admin.PostAsync("/api/v1/admin/releases/1/restore", null);
        Assert.Equal(HttpStatusCode.Created, (await admin.PublishAsync("Old cat.")).StatusCode);

        Assert.Equal(original, await client.GetByteArrayAsync("/recordings/words/cat.wav"));
    }

    private static async Task<JsonElement> ListedAsync(HttpClient admin, string path) =>
        (await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/assets?folder=recordings/words"))).GetProperty("assets").EnumerateArray()
            .Single(asset => asset.GetProperty("path").GetString() == path);
}
