// Traces to: L2-041
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Pibbo.Api.AcceptanceTests.Support;

namespace Pibbo.Api.AcceptanceTests;

public sealed class DraftContentTests : IDisposable
{
    private readonly FixedClock _clock = new(FixedClock.Noon);
    private readonly PibboApiFactory _factory;

    public DraftContentTests() =>
        _factory = new PibboApiFactory().WithServices(services => services.AddSingleton<TimeProvider>(_clock));

    public void Dispose() => _factory.Dispose();

    private static JsonNode CountTheDucks => JsonNode.Parse("""
        {
          "numbers": [2],
          "roundsPerPlay": 2,
          "toys": ["duck"],
          "right": { "text": "Yes! {answer} ducks.", "say": [{ "recording": "/recordings/count/yes.wav" }, { "slot": "answer" }] },
          "hint": { "text": "Count the ducks.", "recording": "/recordings/count/together.wav" }
        }
        """)!;

    // #1 Given a document that passes every check, when PUT /api/v1/admin/documents/{id} is called,
    //    then the draft holds it with who saved it and when, and 201 is returned for a new document
    //    or 200 for a changed one, with its ETag.
    [Fact]
    [Trait("Category", "Critical")]
    public async Task Given_a_document_that_passes_every_check_When_it_is_saved_Then_the_draft_holds_it_with_who_and_when()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        var created = await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", CountTheDucks);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var saved = await Json.ReadAsync(created);
        Assert.Equal("count-the-ducks", saved.GetProperty("id").GetString());
        Assert.Equal("editor-1", saved.GetProperty("savedBy").GetString());
        Assert.Equal(FixedClock.Noon, saved.GetProperty("savedAt").GetDateTimeOffset());
        Assert.Equal(created.Headers.ETag!.Tag, saved.GetProperty("eTag").GetString());

        _clock.Now = FixedClock.Noon.AddMinutes(5);
        var body = CountTheDucks;
        body["roundsPerPlay"] = 4;
        var changed = await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", body, created.Headers.ETag);

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.NotEqual(created.Headers.ETag, changed.Headers.ETag);
        var read = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/documents/count-the-ducks"));
        Assert.Equal(4, read.GetProperty("body").GetProperty("roundsPerPlay").GetInt32());
        Assert.Equal(FixedClock.Noon.AddMinutes(5), read.GetProperty("savedAt").GetDateTimeOffset());
        Assert.Equal("count-the-toys", read.GetProperty("kind").GetString());
    }

    [Fact]
    public async Task Given_a_body_equal_to_the_one_saved_When_it_is_saved_again_Then_its_ETag_is_kept()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, eTag) = await admin.ReadDocumentAsync("interface");

        var response = await admin.PutDocumentAsync("interface", "interface", body, eTag);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(eTag, response.Headers.ETag);
    }

    // #2 Given a document that fails a check, when saved, then 400 names each field and why, and
    //    the draft is unchanged.
    [Fact]
    public async Task Given_a_document_that_fails_a_check_When_saved_Then_400_names_each_field_and_the_draft_is_unchanged()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var body = CountTheDucks;
        body["roundsPerPlay"] = 0;
        body["toys"] = new JsonArray("lion");

        var response = await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", body);

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Equal(
            ["count-the-ducks:roundsPerPlay number-range", "count-the-ducks:toys[0] reference-missing"],
            AdminCalls.Problems(problem).Order(StringComparer.Ordinal));
        Assert.True(problem.GetProperty("errors").TryGetProperty("count-the-ducks:roundsPerPlay", out _));
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/documents/count-the-ducks"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_a_document_of_an_unknown_kind_or_a_malformed_id_When_saved_Then_400()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        var unknown = await admin.PutDocumentAsync("count-the-ducks", "no-such-kind", CountTheDucks);
        var malformed = await admin.PutDocumentAsync("Count_The_Ducks", "count-the-toys", CountTheDucks);

        Assert.Equal(["count-the-ducks: kind-unknown"], AdminCalls.Problems(await ProblemAssert.IsProblemAsync(unknown, HttpStatusCode.BadRequest)));
        var problem = await ProblemAssert.IsProblemAsync(malformed, HttpStatusCode.BadRequest);
        Assert.True(problem.GetProperty("errors").TryGetProperty("id", out _));
    }

    // #3 Given a document that exists, when saved or deleted without If-Match, then 428 is
    //    returned; with an ETag that is no longer current, 412; and the draft is unchanged.
    [Fact]
    public async Task Given_a_document_that_exists_When_saved_or_deleted_without_If_Match_Then_428_and_the_draft_is_unchanged()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, eTag) = await admin.ReadDocumentAsync("interface");
        body["home"]!["title"] = "Hello";

        await ProblemAssert.IsProblemAsync(await admin.PutDocumentAsync("interface", "interface", body), HttpStatusCode.PreconditionRequired);
        await ProblemAssert.IsProblemAsync(await admin.DeleteDocumentAsync("interface"), HttpStatusCode.PreconditionRequired);

        Assert.Equal(eTag, (await admin.ReadDocumentAsync("interface")).ETag);
    }

    [Fact]
    public async Task Given_an_ETag_that_is_no_longer_current_When_saved_or_deleted_Then_412_and_the_draft_is_unchanged()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, stale) = await admin.ReadDocumentAsync("interface");
        body["home"]!["title"] = "First";
        var first = await admin.PutDocumentAsync("interface", "interface", body, stale);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        body["home"]!["title"] = "Second";
        await ProblemAssert.IsProblemAsync(await admin.PutDocumentAsync("interface", "interface", body, stale), HttpStatusCode.PreconditionFailed);
        await ProblemAssert.IsProblemAsync(await admin.DeleteDocumentAsync("interface", stale), HttpStatusCode.PreconditionFailed);
        await ProblemAssert.IsProblemAsync(
            await admin.PutDocumentAsync("interface", "interface", body, new EntityTagHeaderValue(first.Headers.ETag!.Tag, isWeak: true)),
            HttpStatusCode.PreconditionFailed);

        Assert.Equal(first.Headers.ETag, (await admin.ReadDocumentAsync("interface")).ETag);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutDocumentAsync("interface", "interface", body, EntityTagHeaderValue.Any)).StatusCode);
    }

    [Fact]
    public async Task Given_an_id_the_draft_does_not_hold_When_deleted_Then_404()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        await ProblemAssert.IsProblemAsync(await admin.DeleteDocumentAsync("no-such-document", EntityTagHeaderValue.Any), HttpStatusCode.NotFound);
    }

    // #4 Given a change that would leave another document referring to something that is no longer
    //    there, when saved or deleted, then 409 names the documents that use it, and the draft is unchanged.
    [Fact]
    public async Task Given_a_save_that_takes_away_what_another_document_uses_When_saved_Then_409_names_that_document()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, eTag) = await admin.ReadDocumentAsync("things");
        body["things"]!.AsObject().Remove("duck");

        var response = await admin.PutDocumentAsync("things", "things", body, eTag);

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.Conflict);
        Assert.Equal(["count-the-toys:toys[1] reference-missing"], AdminCalls.Problems(problem));
        Assert.Equal(eTag, (await admin.ReadDocumentAsync("things")).ETag);
    }

    [Fact]
    public async Task Given_a_document_others_refer_into_When_deleted_Then_409_names_them_and_it_is_kept()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (_, eTag) = await admin.ReadDocumentAsync("count-the-toys");

        var response = await admin.DeleteDocumentAsync("count-the-toys", eTag);

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.Conflict);
        var documents = problem.GetProperty("problems").EnumerateArray().Select(found => found.GetProperty("document").GetString()!).Distinct().ToArray();
        Assert.Equal(["catalogue"], documents);
        Assert.Equal(eTag, (await admin.ReadDocumentAsync("count-the-toys")).ETag);
    }

    [Fact]
    public async Task Given_a_document_nothing_uses_When_deleted_Then_204_and_it_is_gone()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var created = await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", CountTheDucks);

        var response = await admin.DeleteDocumentAsync("count-the-ducks", created.Headers.ETag);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/documents/count-the-ducks"), HttpStatusCode.NotFound);
    }

    // #5 Given several documents that must change together, when sent to POST /api/v1/admin/changes,
    //    then all are saved or none; POST /api/v1/admin/checks reports the problems of the same change
    //    and saves nothing.
    [Fact]
    public async Task Given_documents_that_must_change_together_When_sent_as_one_change_Then_all_are_saved()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (things, thingsTag) = await admin.ReadDocumentAsync("things");
        things["things"]!.AsObject().Remove("duck");
        var (toys, toysTag) = await admin.ReadDocumentAsync("count-the-toys");
        toys["toys"] = new JsonArray("teddy");

        var response = await admin.PostAsJsonAsync("/api/v1/admin/changes", new
        {
            save = new object[]
            {
                new { id = "things", kind = "things", body = things, ifMatch = thingsTag.Tag },
                new { id = "count-the-toys", kind = "count-the-toys", body = toys, ifMatch = toysTag.Tag },
            },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var applied = await Json.ReadAsync(response);
        var saved = applied.GetProperty("saved").EnumerateArray().ToDictionary(item => item.GetProperty("id").GetString()!, item => item.GetProperty("eTag").GetString());
        Assert.Equal((await admin.ReadDocumentAsync("things")).ETag.Tag, saved["things"]);
        Assert.Equal((await admin.ReadDocumentAsync("count-the-toys")).ETag.Tag, saved["count-the-toys"]);
        Assert.Empty(applied.GetProperty("removed").EnumerateArray());
    }

    [Fact]
    public async Task Given_a_change_with_one_document_that_fails_When_sent_Then_none_is_saved()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (things, thingsTag) = await admin.ReadDocumentAsync("things");
        things["things"]!["teddy"]!["name"] = "Teddy bear";
        var (toys, toysTag) = await admin.ReadDocumentAsync("count-the-toys");
        toys["roundsPerPlay"] = 100;

        var response = await admin.PostAsJsonAsync("/api/v1/admin/changes", new
        {
            save = new object[]
            {
                new { id = "things", kind = "things", body = things, ifMatch = thingsTag.Tag },
                new { id = "count-the-toys", kind = "count-the-toys", body = toys, ifMatch = toysTag.Tag },
            },
        });

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Equal(["count-the-toys:roundsPerPlay number-range"], AdminCalls.Problems(problem));
        Assert.Equal(thingsTag, (await admin.ReadDocumentAsync("things")).ETag);
        Assert.Equal(toysTag, (await admin.ReadDocumentAsync("count-the-toys")).ETag);
    }

    [Fact]
    public async Task Given_a_change_with_a_stale_ETag_When_sent_Then_412_and_none_is_saved()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (things, thingsTag) = await admin.ReadDocumentAsync("things");
        things["things"]!["teddy"]!["name"] = "bear";

        var response = await admin.PostAsJsonAsync("/api/v1/admin/changes", new
        {
            save = new object[] { new { id = "things", kind = "things", body = things, ifMatch = thingsTag.Tag } },
            remove = new object[] { new { id = "interface", ifMatch = "\"not-its-etag\"" } },
        });

        await ProblemAssert.IsProblemAsync(response, HttpStatusCode.PreconditionFailed);
        Assert.Equal(thingsTag, (await admin.ReadDocumentAsync("things")).ETag);
    }

    // #3 (for a change) Given a document that exists, when saved or deleted without If-Match, then
    //    428 is returned and the draft is unchanged: an item of POST /changes carries it as ifMatch.
    [Fact]
    public async Task Given_a_change_that_saves_or_removes_a_document_that_exists_without_ifMatch_When_sent_Then_428_and_none_is_saved()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, eTag) = await admin.ReadDocumentAsync("interface");
        body["home"]!["title"] = "Hello";
        var (_, thingsTag) = await admin.ReadDocumentAsync("things");

        var save = await admin.PostAsJsonAsync("/api/v1/admin/changes", new
        {
            save = new object[]
            {
                new { id = "interface", kind = "interface", body },
                new { id = "count-the-ducks", kind = "count-the-toys", body = CountTheDucks },
            },
        });
        var remove = await admin.PostAsJsonAsync("/api/v1/admin/changes", new { remove = new object[] { new { id = "things" } } });

        await ProblemAssert.IsProblemAsync(save, HttpStatusCode.PreconditionRequired);
        await ProblemAssert.IsProblemAsync(remove, HttpStatusCode.PreconditionRequired);
        Assert.Equal(eTag, (await admin.ReadDocumentAsync("interface")).ETag);
        Assert.Equal(thingsTag, (await admin.ReadDocumentAsync("things")).ETag);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/documents/count-the-ducks"), HttpStatusCode.NotFound);

        // A new document needs no ifMatch, and "*" matches whatever the draft holds.
        var applied = await admin.PostAsJsonAsync("/api/v1/admin/changes", new
        {
            save = new object[]
            {
                new { id = "interface", kind = "interface", body, ifMatch = "*" },
                new { id = "count-the-ducks", kind = "count-the-toys", body = CountTheDucks },
            },
        });
        Assert.Equal(HttpStatusCode.OK, applied.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/admin/changes", """{ "save": [null] }""")]
    [InlineData("/api/v1/admin/changes", """{ "remove": [null] }""")]
    [InlineData("/api/v1/admin/checks", """{ "save": [null] }""")]
    [InlineData("/api/v1/admin/checks", """{ "remove": [null] }""")]
    public async Task Given_a_change_with_an_item_that_is_null_When_sent_Then_400_problem_details(string path, string change)
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        var response = await admin.PostAsync(path, new StringContent(change, System.Text.Encoding.UTF8, "application/json"));

        await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Given_a_change_When_checked_Then_its_problems_are_reported_and_nothing_is_saved()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (things, thingsTag) = await admin.ReadDocumentAsync("things");
        things["things"]!.AsObject().Remove("duck");

        var failing = await admin.PostAsJsonAsync("/api/v1/admin/checks", new { save = new[] { new { id = "things", kind = "things", body = things } } });
        var passing = await admin.PostAsJsonAsync("/api/v1/admin/checks", new { remove = new[] { new { id = "interface" } } });

        var report = await Json.ReadAsync(failing);
        Assert.False(report.GetProperty("passes").GetBoolean());
        Assert.Equal(["count-the-toys:toys[1] reference-missing"], AdminCalls.Problems(report));
        Assert.True((await Json.ReadAsync(passing)).GetProperty("passes").GetBoolean());
        Assert.Equal(thingsTag, (await admin.ReadDocumentAsync("things")).ETag);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/admin/documents/interface")).StatusCode);
    }

    // #6 Given the draft, when GET /api/v1/admin/documents is called, then each document is listed
    //    with its kind, ETag, who saved it and when, and whether it differs from the published release.
    [Fact]
    public async Task Given_the_draft_When_it_is_listed_Then_each_document_says_whether_it_differs_from_the_release()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var created = await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", CountTheDucks);
        Assert.Equal(HttpStatusCode.Created, (await admin.PublishAsync()).StatusCode);
        await admin.DeleteDocumentAsync("count-the-ducks", created.Headers.ETag);
        _clock.Now = FixedClock.Noon.AddHours(1);
        await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello");

        var listing = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/documents"));

        var documents = listing.GetProperty("documents").EnumerateArray().ToDictionary(document => document.GetProperty("id").GetString()!);
        Assert.Equal(["catalogue", "count-the-toys", "interface", "lessons", "lexicon", "numbers", "sound-it-out", "things"], documents.Keys.ToArray());
        Assert.True(documents["interface"].GetProperty("changed").GetBoolean());
        Assert.Equal("editor-1", documents["interface"].GetProperty("savedBy").GetString());
        Assert.Equal(FixedClock.Noon.AddHours(1), documents["interface"].GetProperty("savedAt").GetDateTimeOffset());
        Assert.False(documents["things"].GetProperty("changed").GetBoolean());
        Assert.Equal("content-pack", documents["things"].GetProperty("savedBy").GetString());
        Assert.Equal("things", documents["things"].GetProperty("kind").GetString());
        Assert.Equal((await admin.ReadDocumentAsync("things")).ETag.Tag, documents["things"].GetProperty("eTag").GetString());
        Assert.Equal(["count-the-ducks"], Json.Strings(listing.GetProperty("removed")));
    }

    // #7 Given a draft that differs from the published release, when any public endpoint is called,
    //    then only the published release is served.
    [Fact]
    public async Task Given_a_draft_that_differs_from_the_release_When_a_public_endpoint_is_called_Then_only_the_release_is_served()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var client = _factory.CreateHttpsClient();
        var before = await client.GetAsync("/api/v1/content/manifest");
        Assert.Equal(HttpStatusCode.OK, (await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", CountTheDucks)).StatusCode);
        var draft = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/preview/documents/interface"));
        Assert.Equal("Hello", draft.GetProperty("content").GetProperty("home").GetProperty("title").GetString());

        var title = (await Json.ReadAsync(await client.GetAsync("/api/v1/documents/interface"))).GetProperty("content").GetProperty("home").GetProperty("title").GetString();

        Assert.Equal("Pibbo", title);
        await ProblemAssert.IsProblemAsync(await client.GetAsync("/api/v1/documents/count-the-ducks"), HttpStatusCode.NotFound);
        Assert.Equal(before.Headers.ETag, (await client.GetAsync("/api/v1/content/manifest")).Headers.ETag);
    }

    // #8 Given a staff token, when GET /api/v1/admin/preview/… is called for the manifest, an
    //    activity, a lesson or a document, then the draft is returned in the shape the public API serves.
    [Fact]
    public async Task Given_a_changed_draft_When_previewed_Then_it_is_returned_in_the_shape_the_public_API_serves()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", CountTheDucks);
        await admin.EditDocumentAsync("lessons", body => body["lessons"]![0]!["title"] = "Sounds first");

        var manifest = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/preview/manifest"));
        var activity = await admin.GetAsync("/api/v1/admin/preview/activities/count-the-ducks");
        var lesson = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/preview/lessons/first-sounds"));
        var document = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/preview/documents/things"));

        Assert.Equal("draft", manifest.GetProperty("contentVersion").GetString());
        Assert.Contains("count-the-ducks", manifest.GetProperty("documents").EnumerateArray().Select(item => item.GetProperty("id").GetString()));
        Assert.Equal(HttpStatusCode.OK, activity.StatusCode);
        var ducks = await Json.ReadAsync(activity);
        Assert.Equal("duck", ducks.GetProperty("content").GetProperty("toys")[0].GetProperty("kind").GetString());
        Assert.Equal(["/pictures/count/duck.svg"], Json.Strings(ducks.GetProperty("pictures")));
        Assert.True(ducks.GetProperty("numbers").TryGetProperty("3", out _));
        Assert.Equal("Sounds first", lesson.GetProperty("title").GetString());
        Assert.Equal("things", document.GetProperty("kind").GetString());

        var openApi = await Json.ReadAsync(await _factory.CreateHttpsClient().GetAsync("/openapi/v1.json"));
        Json.AssertMatchesSchema(Json.SchemaOf(openApi, "/api/v1/activities/{id}"), ducks);
        Json.AssertMatchesSchema(Json.SchemaOf(openApi, "/api/v1/lessons/{id}"), lesson);
        Json.AssertMatchesSchema(Json.SchemaOf(openApi, "/api/v1/documents/{id}"), document);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/preview/activities/things"), HttpStatusCode.NotFound);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/preview/documents/Not_An_Id"), HttpStatusCode.BadRequest);
    }

    // #9 Given the draft, when GET /api/v1/admin/export is called, then every document is returned as
    //    one content pack; sending that pack to POST /api/v1/admin/changes on an empty draft gives the same ETags.
    [Fact]
    public async Task Given_the_draft_When_exported_and_applied_to_another_store_Then_the_ETags_are_the_same()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        await admin.PutDocumentAsync("count-the-ducks", "count-the-toys", CountTheDucks);

        var export = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/export"));

        var documents = export.GetProperty("documents").EnumerateArray().ToArray();
        Assert.Equal(9, documents.Length);
        Assert.All(documents, document => Assert.Equal(["body", "id", "kind"], document.EnumerateObject().Select(property => property.Name).Order()));
        Assert.Equal(25, export.GetProperty("assets").GetArrayLength());

        // Another store, emptied first: no document in its draft and no file in its library.
        using var other = new PibboApiFactory();
        var otherAdmin = other.CreateAdminClient(AdminTokens.Editor());
        Assert.Equal(HttpStatusCode.OK, (await otherAdmin.PostAsJsonAsync("/api/v1/admin/changes", new { save = Array.Empty<object>(), replaceAll = true })).StatusCode);
        foreach (var asset in (await Json.ReadAsync(await otherAdmin.GetAsync("/api/v1/admin/export"))).GetProperty("assets").EnumerateArray())
        {
            Assert.Equal(HttpStatusCode.NoContent, (await otherAdmin.DeleteAsync($"/api/v1/admin/assets{asset.GetProperty("path").GetString()}")).StatusCode);
        }

        var empty = await Json.ReadAsync(await otherAdmin.GetAsync("/api/v1/admin/export"));
        Assert.Equal(0, empty.GetProperty("documents").GetArrayLength());
        Assert.Equal(0, empty.GetProperty("assets").GetArrayLength());

        // The pack's files go into the library first, then the pack is sent as one change.
        foreach (var asset in export.GetProperty("assets").EnumerateArray())
        {
            var path = asset.GetProperty("path").GetString()!;
            var bytes = await admin.GetByteArrayAsync($"/api/v1/admin/assets{path}");
            Assert.Equal(HttpStatusCode.Created, (await otherAdmin.UploadAsync(path, bytes)).StatusCode);
        }

        var applied = await otherAdmin.PostAsJsonAsync("/api/v1/admin/changes", new
        {
            save = documents.Select(document => new { id = document.GetProperty("id").GetString(), kind = document.GetProperty("kind").GetString(), body = document.GetProperty("body") }),
            replaceAll = true,
        });
        Assert.Equal(HttpStatusCode.OK, applied.StatusCode);
        Assert.Equal(await TagsAsync(admin), await TagsAsync(otherAdmin));
        // The same files under the same paths; an uploaded SVG is sanitised, so its hash may differ from the pack's bytes.
        var copied = await Json.ReadAsync(await otherAdmin.GetAsync("/api/v1/admin/export"));
        Assert.Equal(Files(export), Files(copied));
    }

    private static string[] Files(JsonElement export) =>
        export.GetProperty("assets").EnumerateArray().Select(asset => $"{asset.GetProperty("path").GetString()} {asset.GetProperty("type").GetString()}").ToArray();

    private static async Task<string[]> TagsAsync(HttpClient admin) =>
        (await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/documents"))).GetProperty("documents").EnumerateArray()
            .Select(document => $"{document.GetProperty("id").GetString()} {document.GetProperty("eTag").GetString()}")
            .ToArray();
}
