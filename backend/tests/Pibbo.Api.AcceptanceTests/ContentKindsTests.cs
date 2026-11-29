// Traces to: L2-040
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pibbo.Api.AcceptanceTests.Support;

namespace Pibbo.Api.AcceptanceTests;

public sealed class ContentKindsTests : IDisposable
{
    private readonly PibboApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    // #1 Given the kind definitions, when the backend starts, then each is read and checked; with
    //    one that is not well formed, /health/ready answers 503 and the reason is logged.
    [Fact]
    public async Task Given_a_kind_that_is_not_well_formed_When_the_backend_starts_Then_ready_is_503_and_the_reason_is_logged()
    {
        var root = Directory.CreateTempSubdirectory("pibbo-content-").FullName;
        try
        {
            Folders.Copy(PibboApiFactory.FixtureContentRoot, root);
            var things = Path.Combine(root, "kinds", "things.json");
            File.WriteAllText(things, File.ReadAllText(things).Replace("\"type\": \"picture\"", "\"type\": \"photograph\""));
            using var factory = new PibboApiFactory().WithSetting("Content:Root", root);
            var client = factory.CreateHttpsClient();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
            await ProblemAssert.IsProblemAsync(await client.GetAsync("/api/v1/content/manifest"), HttpStatusCode.ServiceUnavailable);
            Assert.Contains(factory.Logs.Entries, entry => entry.Message.Contains("things") && entry.Message.Contains("not well formed"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // #2 Given a document, when checked, then every field is checked against its kind: its type,
    //    whether it is required, text against the allow-list and its length, a whole number against
    //    its range, a list against its size and uniqueness, a choice against its values, and no
    //    field the kind does not name.
    [Fact]
    [Trait("Category", "Critical")]
    public async Task Given_a_document_When_checked_Then_every_field_is_checked_against_its_kind()
    {
        var body = JsonNode.Parse("""
            {
              "numbers": [2, 2],
              "roundsPerPlay": 99,
              "toys": [],
              "right": { "text": "Yes! {answer} toys.", "say": [{ "recording": "/recordings/count/yes.wav" }] },
              "hint": { "text": "Let’s count them <b>together</b>.", "recording": "/recordings/count/together.wav" },
              "colour": "red"
            }
            """)!;

        var report = await CheckAsync(new { save = new[] { new { id = "count-the-toys", kind = "count-the-toys", body } } });

        Assert.False(report.GetProperty("passes").GetBoolean());
        var problems = Problems(report);
        Assert.Contains("count-the-toys:numbers[1] list-unique", problems);
        Assert.Contains("count-the-toys:roundsPerPlay number-range", problems);
        Assert.Contains("count-the-toys:toys list-size", problems);
        Assert.Contains("count-the-toys:hint.text text-characters", problems);
        Assert.Contains("count-the-toys:colour field-unknown", problems);
    }

    [Fact]
    public async Task Given_a_document_with_a_value_of_the_wrong_type_or_a_missing_field_When_checked_Then_each_is_named()
    {
        var report = await CheckAsync(new
        {
            save = new[] { new { id = "count-the-toys", kind = "count-the-toys", body = JsonNode.Parse("""{ "numbers": "two", "roundsPerPlay": 3, "toys": ["teddy"], "right": { "text": "Yes!", "say": [{ "recording": "/recordings/count/yes.wav" }] } }""") } },
        });

        var problems = Problems(report);
        Assert.Contains("count-the-toys:numbers type", problems);
        Assert.Contains("count-the-toys:hint field-missing", problems);
    }

    // #3 Given a field that names a picture or a recording, when checked, then the path is well
    //    formed, in the right folder and in the asset library.
    [Theory]
    [InlineData("/recordings/count/teddy.svg", "asset-path")]
    [InlineData("/pictures/count/../teddy.svg", "asset-path")]
    [InlineData("/pictures/count/lion.svg", "asset-missing")]
    public async Task Given_a_picture_field_When_checked_Then_its_path_is_well_formed_in_its_folder_and_in_the_library(string path, string code)
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, _) = await admin.ReadDocumentAsync("things");
        body["things"]!["teddy"]!["picture"] = path;

        var report = await CheckAsync(new { save = new[] { new { id = "things", kind = "things", body } } });

        Assert.Equal([$"things:things.teddy.picture {code}"], Problems(report));
    }

    // #4 Given a field that refers to an entry of a document, when checked, then that entry exists.
    [Fact]
    public async Task Given_a_reference_to_an_entry_When_checked_Then_the_entry_exists()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, _) = await admin.ReadDocumentAsync("count-the-toys");
        body["toys"] = new JsonArray("teddy", "lion");

        var report = await CheckAsync(new { save = new[] { new { id = "count-the-toys", kind = "count-the-toys", body } } });

        Assert.Equal(["count-the-toys:toys[1] reference-missing"], Problems(report));
    }

    // #5 Given a kind with content rules, when a document is checked, then each rule is applied:
    //    a word's sounds spell it ... every number an activity can say is recorded.
    [Fact]
    public async Task Given_kinds_with_content_rules_When_documents_are_checked_Then_each_rule_is_applied()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (lexicon, _) = await admin.ReadDocumentAsync("lexicon");
        lexicon["words"]!["cat"]!["sounds"] = new JsonArray("d", "o", "g");
        var (toys, _) = await admin.ReadDocumentAsync("count-the-toys");
        toys["numbers"] = new JsonArray(2, 5);

        var report = await CheckAsync(new
        {
            save = new object[]
            {
                new { id = "lexicon", kind = "lexicon", body = lexicon },
                new { id = "count-the-toys", kind = "count-the-toys", body = toys },
            },
        });

        var problems = Problems(report);
        Assert.Contains(problems, problem => problem.StartsWith("lexicon:words.cat", StringComparison.Ordinal) && problem.EndsWith(" rule-word-spelling", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.StartsWith("count-the-toys:", StringComparison.Ordinal) && problem.EndsWith(" rule-numbers-recorded", StringComparison.Ordinal));
    }

    // #6 Given a problem, when reported, then it names the document, the field's path, a code and a
    //    message, and never repeats what was sent.
    [Fact]
    public async Task Given_a_problem_When_reported_Then_it_names_the_document_path_code_and_message_and_never_repeats_what_was_sent()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, eTag) = await admin.ReadDocumentAsync("interface");
        body["home"]!["title"] = "<script>steal('mia-rose')</script>";

        var response = await admin.PutDocumentAsync("interface", "interface", body, eTag);

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
        var found = Assert.Single(problem.GetProperty("problems").EnumerateArray());
        Assert.Equal("interface", found.GetProperty("document").GetString());
        Assert.Equal("home.title", found.GetProperty("path").GetString());
        Assert.Equal("text-characters", found.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(found.GetProperty("message").GetString()));
        Assert.True(problem.GetProperty("errors").TryGetProperty("interface:home.title", out _));
        Assert.DoesNotContain("mia-rose", problem.GetRawText());
        Assert.DoesNotContain("script", problem.GetRawText());
    }

    // #7 Given a staff token, when GET /api/v1/admin/kinds or GET /api/v1/admin/kinds/{kind} is
    //    called, then the kind definitions are returned, so an editor's form can be drawn from them.
    [Fact]
    public async Task Given_a_staff_token_When_the_kinds_are_asked_for_Then_every_kind_and_the_shared_definitions_are_returned()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        var response = await admin.GetAsync("/api/v1/admin/kinds");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var kinds = await Json.ReadAsync(response);
        Assert.True(kinds.GetProperty("definitions").TryGetProperty("line", out _));
        Assert.Equal(
            ["catalogue", "count-the-toys", "interface", "lessons", "lexicon", "numbers", "sound-it-out", "things"],
            kinds.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetProperty("kind").GetString()!).ToArray());
    }

    [Fact]
    public async Task Given_a_staff_token_When_one_kind_is_asked_for_Then_it_carries_the_shared_definitions_it_uses()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());

        var kind = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/kinds/count-the-toys"));

        Assert.Equal("count-the-toys", kind.GetProperty("kind").GetString());
        Assert.True(kind.GetProperty("activity").GetBoolean());
        Assert.Equal("template", kind.GetProperty("fields").GetProperty("right").GetProperty("fields").GetProperty("text").GetProperty("type").GetString());
        Assert.True(kind.GetProperty("definitions").TryGetProperty("roundsPerPlay", out _));
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/kinds/no-such-kind"), HttpStatusCode.NotFound);
        await ProblemAssert.IsProblemAsync(await admin.GetAsync("/api/v1/admin/kinds/Not_A_Kind"), HttpStatusCode.BadRequest);
    }

    // #9 Given a text with slots, when checked, then its text is on the allow-list and it names only
    //    the slots its kind declares.
    [Theory]
    [InlineData("Yes! {count} toys.", "template-slot")]
    [InlineData("Yes! {Answer} toys.", "template-slot")]
    [InlineData("Yes! <{answer}> toys.", "text-characters")]
    public async Task Given_a_composed_line_When_checked_Then_it_names_only_the_slots_its_kind_declares(string text, string code)
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, _) = await admin.ReadDocumentAsync("count-the-toys");
        body["right"]!["text"] = text;

        var report = await CheckAsync(new { save = new[] { new { id = "count-the-toys", kind = "count-the-toys", body } } });

        Assert.Equal([$"count-the-toys:right.text {code}"], Problems(report));
    }

    private async Task<JsonElement> CheckAsync(object change)
    {
        var response = await _factory.CreateAdminClient(AdminTokens.Editor()).PostAsJsonAsync("/api/v1/admin/checks", change);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Json.ReadAsync(response);
    }

    private static string[] Problems(JsonElement report) => AdminCalls.Problems(report);
}
