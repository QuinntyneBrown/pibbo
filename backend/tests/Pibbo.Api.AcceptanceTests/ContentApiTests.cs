// Traces to: L2-027
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Pibbo.Api.AcceptanceTests.Support;
using Pibbo.Application.Abstractions;
using Pibbo.Infrastructure.Stores;

namespace Pibbo.Api.AcceptanceTests;

public sealed class ContentApiTests : IDisposable
{
    private readonly PibboApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    // #1 Given a valid activity id, when GET /api/v1/activities/{id} is called,
    //    then 200 is returned with JSON matching the published OpenAPI schema.
    [Fact]
    [Trait("Category", "Critical")]
    public async Task Given_a_valid_activity_id_When_it_is_asked_for_Then_200_matches_the_published_schema()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.GetAsync("/api/v1/activities/count-the-toys");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var activity = await Json.ReadAsync(response);
        Assert.Equal("count-the-toys", activity.GetProperty("id").GetString());
        Assert.Equal("count-the-toys", activity.GetProperty("kind").GetString());
        Assert.Equal("count", activity.GetProperty("group").GetString());
        Assert.Equal("Count the toys", activity.GetProperty("name").GetString());
        Assert.Equal("1 2 3", activity.GetProperty("glyph").GetString());
        Assert.Equal("/recordings/home/count-the-toys.wav", activity.GetProperty("recording").GetString());
        Assert.Equal("/count/toys", activity.GetProperty("path").GetString());
        Assert.Equal(3, activity.GetProperty("content").GetProperty("roundsPerPlay").GetInt32());

        var openApi = await Json.ReadAsync(await client.GetAsync("/openapi/v1.json"));
        Json.AssertMatchesSchema(Json.SchemaOf(openApi, "/api/v1/activities/{id}"), activity);
    }

    [Fact]
    public async Task Given_a_valid_lesson_id_When_it_is_asked_for_Then_200_with_what_the_lesson_holds()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.GetAsync("/api/v1/lessons/first-sounds");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lesson = await Json.ReadAsync(response);
        Assert.Equal("first-sounds", lesson.GetProperty("id").GetString());
        Assert.Equal("Lesson 1", lesson.GetProperty("kicker").GetString());
        Assert.Equal("First sounds", lesson.GetProperty("title").GetString());
        Assert.Equal("/recordings/home/first-sounds.wav", lesson.GetProperty("recording").GetString());
        Assert.Equal(["count-the-toys", "sound-it-out"], Json.Strings(lesson.GetProperty("activities")));

        var openApi = await Json.ReadAsync(await client.GetAsync("/openapi/v1.json"));
        Json.AssertMatchesSchema(Json.SchemaOf(openApi, "/api/v1/lessons/{id}"), lesson);
    }

    // #2 Given an unknown id, when called, then 404 with an RFC 9457 problem-details body.
    [Theory]
    [InlineData("/api/v1/activities/no-such-activity")]
    [InlineData("/api/v1/lessons/no-such-lesson")]
    [InlineData("/api/v1/documents/no-such-document")]
    [InlineData("/api/v1/activities/numbers")]
    public async Task Given_an_unknown_id_When_it_is_asked_for_Then_404_problem_details(string path)
    {
        var response = await _factory.CreateHttpsClient().GetAsync(path);

        await ProblemAssert.IsProblemAsync(response, HttpStatusCode.NotFound);
    }

    // #3 Given an id not matching ^[a-z0-9-]{1,64}$, when called, then 400 problem details
    //    and no lookup is made.
    [Theory]
    [InlineData("Count-The-Toys")]
    [InlineData("count_the_toys")]
    [InlineData("count.the.toys")]
    [InlineData("count%20toys")]
    [InlineData("a-very-long-id-a-very-long-id-a-very-long-id-a-very-long-id-a-very-65")]
    public async Task Given_an_id_that_is_not_well_formed_When_it_is_asked_for_Then_400_and_no_lookup(string id)
    {
        var counter = new CountingReleaseStore.Counter();
        _factory.WithServices(services => services.AddScoped<IReleaseStore>(provider =>
            new CountingReleaseStore(provider.GetRequiredService<EfReleaseStore>(), counter)));
        var client = _factory.CreateHttpsClient();

        foreach (var route in new[] { "activities", "lessons", "documents" })
        {
            var response = await client.GetAsync($"/api/v1/{route}/{id}");

            var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
            Assert.Contains("^[a-z0-9-]{1,64}$", problem.GetProperty("errors").GetProperty("id")[0].GetString());
            Assert.DoesNotContain(Uri.UnescapeDataString(id), problem.GetRawText());
        }

        Assert.Equal(0, counter.Lookups);

        // The counter does count: a well-formed id is looked up.
        await client.GetAsync("/api/v1/activities/count-the-toys");
        Assert.True(counter.Lookups > 0);
    }

    // #4 Given the manifest, when returned, then it carries a content version and an ETag;
    //    a request with a matching If-None-Match gets 304.
    [Fact]
    public async Task Given_the_manifest_When_returned_Then_it_carries_a_content_version_and_an_ETag()
    {
        var response = await _factory.CreateHttpsClient().GetAsync("/api/v1/content/manifest");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Headers.ETag);
        Assert.False(response.Headers.ETag!.IsWeak);
        Assert.True(response.Headers.CacheControl?.NoCache);
        var manifest = await Json.ReadAsync(response);
        Assert.Equal("1", manifest.GetProperty("contentVersion").GetString());
        Assert.Equal(JsonValueKind.String, manifest.GetProperty("publishedAt").ValueKind);
        Assert.Equal(
            ["count-the-toys", "sound-it-out"],
            manifest.GetProperty("activities").EnumerateArray().Select(activity => activity.GetProperty("id").GetString()!).ToArray());
        var lesson = Assert.Single(manifest.GetProperty("lessons").EnumerateArray());
        Assert.Equal("first-sounds", lesson.GetProperty("id").GetString());
        Assert.Equal("First sounds", lesson.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Given_a_matching_If_None_Match_When_the_manifest_is_asked_for_Then_304_with_no_body()
    {
        var client = _factory.CreateHttpsClient();
        var first = await client.GetAsync("/api/v1/content/manifest");

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/content/manifest");
        request.Headers.IfNoneMatch.Add(first.Headers.ETag!);
        var second = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
        Assert.Equal(first.Headers.ETag, second.Headers.ETag);
        Assert.Empty(await second.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Given_another_ETag_When_the_manifest_is_asked_for_Then_200_with_the_manifest()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/content/manifest");
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue("\"some-older-content\""));

        var response = await _factory.CreateHttpsClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // #6 Given an activity, when returned, then it carries its kind and all of its content, with
    //    each reference to a shared word, sound, number or thing filled in, and the path of every
    //    picture and recording that content names.
    [Fact]
    public async Task Given_an_activity_When_returned_Then_its_references_are_filled_in_and_every_file_it_names_is_listed()
    {
        var activity = await Json.ReadAsync(await _factory.CreateHttpsClient().GetAsync("/api/v1/activities/count-the-toys"));

        var content = activity.GetProperty("content");
        Assert.Equal([2, 3], content.GetProperty("numbers").EnumerateArray().Select(number => number.GetInt32()).ToArray());
        var teddy = content.GetProperty("toys")[0];
        Assert.Equal("teddy", teddy.GetProperty("kind").GetString());
        Assert.Equal("teddy", teddy.GetProperty("name").GetString());
        Assert.Equal("/pictures/count/teddy.svg", teddy.GetProperty("picture").GetString());
        Assert.False(teddy.TryGetProperty("plural", out _));
        Assert.Equal("Yes! {answer} toys.", content.GetProperty("right").GetProperty("text").GetString());

        var numbers = activity.GetProperty("numbers");
        Assert.Equal(["1", "2", "3", "4"], numbers.EnumerateObject().Select(number => number.Name).ToArray());
        Assert.Equal("three", numbers.GetProperty("3").GetProperty("word").GetString());
        Assert.Equal("/recordings/numbers/3.wav", numbers.GetProperty("3").GetProperty("recording").GetString());

        Assert.Equal(["/pictures/count/duck.svg", "/pictures/count/teddy.svg"], Json.Strings(activity.GetProperty("pictures")));
        Assert.Equal(
            [
                "/recordings/count/together.wav",
                "/recordings/count/yes.wav",
                "/recordings/numbers/1.wav",
                "/recordings/numbers/2.wav",
                "/recordings/numbers/3.wav",
                "/recordings/numbers/4.wav",
            ],
            Json.Strings(activity.GetProperty("recordings")));
    }

    // #6 ... and the path of every picture and recording that content names: a number's beat is
    //    served only when its rule asks for beats, so every path under numbers is in recordings.
    [Fact]
    public async Task Given_a_number_with_a_beat_its_rule_does_not_ask_for_When_the_activity_is_returned_Then_the_beat_is_not_served()
    {
        var client = _factory.CreateHttpsClient();

        var activity = await Json.ReadAsync(await client.GetAsync("/api/v1/activities/count-the-toys"));

        var recordings = Json.Strings(activity.GetProperty("recordings"));
        Assert.False(activity.GetProperty("numbers").GetProperty("2").TryGetProperty("beat", out _));
        Assert.DoesNotContain("/recordings/numbers/5.wav", recordings);
        foreach (var number in activity.GetProperty("numbers").EnumerateObject())
        {
            foreach (var path in number.Value.EnumerateObject().Where(field => field.Name is "recording" or "beat"))
            {
                Assert.Contains(path.Value.GetString(), recordings);
            }
        }

        // The numbers document names the beat itself, so it serves it and lists it.
        var numbers = await Json.ReadAsync(await client.GetAsync("/api/v1/documents/numbers"));
        Assert.Equal("/recordings/numbers/5.wav", numbers.GetProperty("content").GetProperty("numbers").GetProperty("2").GetProperty("beat").GetString());
        Assert.Contains("/recordings/numbers/5.wav", Json.Strings(numbers.GetProperty("recordings")));
    }

    [Fact]
    public async Task Given_an_activity_of_words_When_returned_Then_each_word_carries_its_sounds()
    {
        var activity = await Json.ReadAsync(await _factory.CreateHttpsClient().GetAsync("/api/v1/activities/sound-it-out"));

        var cat = activity.GetProperty("content").GetProperty("words")[0];
        Assert.Equal("cat", cat.GetProperty("word").GetString());
        Assert.Equal("/recordings/sounds/c.wav", cat.GetProperty("sounds")[0].GetProperty("recording").GetString());
        Assert.Contains("/recordings/sounds/c.wav", Json.Strings(activity.GetProperty("recordings")));
        Assert.Contains("/pictures/words/cat.svg", Json.Strings(activity.GetProperty("pictures")));
    }

    // #7 Given the id of any other published document, when GET /api/v1/documents/{id} is called,
    //    then 200 is returned with its kind and its content; an unknown id is 404 and a malformed one 400.
    [Theory]
    [InlineData("catalogue")]
    [InlineData("interface")]
    [InlineData("lessons")]
    [InlineData("numbers")]
    [InlineData("lexicon")]
    [InlineData("things")]
    [InlineData("count-the-toys")]
    public async Task Given_a_published_document_When_it_is_asked_for_Then_200_with_its_kind_and_content(string id)
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.GetAsync($"/api/v1/documents/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoCache);
        var document = await Json.ReadAsync(response);
        Assert.Equal(id, document.GetProperty("id").GetString());
        Assert.Equal(id, document.GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.Object, document.GetProperty("content").ValueKind);
        var openApi = await Json.ReadAsync(await client.GetAsync("/openapi/v1.json"));
        Json.AssertMatchesSchema(Json.SchemaOf(openApi, "/api/v1/documents/{id}"), document);
    }

    // #8 Given the manifest, when returned, then it lists every document with its kind and ETag,
    //    and every picture and recording with its hash, size and type.
    [Fact]
    public async Task Given_the_manifest_When_returned_Then_each_document_and_file_carries_the_tag_its_own_answer_has()
    {
        var client = _factory.CreateHttpsClient();

        var manifest = await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"));

        var documents = manifest.GetProperty("documents").EnumerateArray().ToArray();
        Assert.Equal(
            ["catalogue", "count-the-toys", "interface", "lessons", "lexicon", "numbers", "sound-it-out", "things"],
            documents.Select(document => document.GetProperty("id").GetString()!).ToArray());
        foreach (var document in documents)
        {
            var answer = await client.GetAsync($"/api/v1/documents/{document.GetProperty("id").GetString()}");
            Assert.Equal(document.GetProperty("eTag").GetString(), answer.Headers.ETag!.Tag);
            Assert.Equal(document.GetProperty("kind").GetString(), (await Json.ReadAsync(answer)).GetProperty("kind").GetString());
        }

        foreach (var activity in manifest.GetProperty("activities").EnumerateArray())
        {
            var answer = await client.GetAsync($"/api/v1/activities/{activity.GetProperty("id").GetString()}");
            Assert.Equal(activity.GetProperty("eTag").GetString(), answer.Headers.ETag!.Tag);
        }

        var assets = manifest.GetProperty("assets").EnumerateArray().ToArray();
        Assert.Equal(25, assets.Length);
        Assert.Equal(
            assets.Select(asset => asset.GetProperty("path").GetString()).Order(StringComparer.Ordinal),
            assets.Select(asset => asset.GetProperty("path").GetString()));
        var cat = assets.Single(asset => asset.GetProperty("path").GetString() == "/pictures/words/cat.svg");
        Assert.Equal("image/svg+xml", cat.GetProperty("type").GetString());
        Assert.Equal(60, cat.GetProperty("size").GetInt64());
        var file = await client.GetAsync("/pictures/words/cat.svg");
        Assert.Equal($"\"{cat.GetProperty("hash").GetString()}\"", file.Headers.ETag!.Tag);
    }

    // #9 Given a new release in which a document did not change, when that document is asked for
    //    with the ETag it had before, then 304 is returned.
    [Fact]
    public async Task Given_a_new_release_in_which_a_document_did_not_change_When_asked_with_its_old_ETag_Then_304()
    {
        var client = _factory.CreateHttpsClient();
        var lessons = await client.GetAsync("/api/v1/documents/lessons");
        var lesson = await client.GetAsync("/api/v1/lessons/first-sounds");
        var activity = await client.GetAsync("/api/v1/activities/count-the-toys");
        var changing = await client.GetAsync("/api/v1/documents/interface");
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello");
        Assert.Equal(HttpStatusCode.Created, (await admin.PublishAsync()).StatusCode);

        Assert.Equal(HttpStatusCode.NotModified, (await GetWithAsync(client, "/api/v1/documents/lessons", lessons)).StatusCode);
        Assert.Equal(HttpStatusCode.NotModified, (await GetWithAsync(client, "/api/v1/lessons/first-sounds", lesson)).StatusCode);
        Assert.Equal(HttpStatusCode.NotModified, (await GetWithAsync(client, "/api/v1/activities/count-the-toys", activity)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetWithAsync(client, "/api/v1/documents/interface", changing)).StatusCode);
    }

    // "plus recordings and pictures"
    [Theory]
    [InlineData("/recordings/home/count-the-toys.wav", "audio/wav")]
    [InlineData("/pictures/words/cat.svg", "image/svg+xml")]
    public async Task Given_a_recording_or_picture_in_the_release_When_fetched_Then_it_is_served_with_its_hash_as_ETag(
        string path,
        string contentType)
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.Matches("^\"[0-9a-f]{64}\"$", response.Headers.ETag!.Tag);
        Assert.False(response.Headers.ETag.IsWeak);
        Assert.True(response.Headers.CacheControl?.NoCache);
        var fixture = await File.ReadAllBytesAsync(Path.Combine(PibboApiFactory.FixtureContentRoot, "assets", path.TrimStart('/')));
        Assert.Equal(fixture, await response.Content.ReadAsByteArrayAsync());

        var again = new HttpRequestMessage(HttpMethod.Get, path);
        again.Headers.IfNoneMatch.Add(response.Headers.ETag);
        var notModified = await client.SendAsync(again);
        Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);
        Assert.Empty(await notModified.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("/content.json")]
    [InlineData("/recordings/home/missing.wav")]
    [InlineData("/recordings/../content.json")]
    [InlineData("/pictures/Words/Cat.svg")]
    public async Task Given_a_path_the_release_does_not_hold_When_fetched_Then_404(string path)
    {
        var response = await _factory.CreateHttpsClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static Task<HttpResponseMessage> GetWithAsync(HttpClient client, string path, HttpResponseMessage before)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.IfNoneMatch.Add(before.Headers.ETag!);
        return client.SendAsync(request);
    }
}
