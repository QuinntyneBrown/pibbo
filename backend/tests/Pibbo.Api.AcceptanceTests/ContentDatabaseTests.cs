// Traces to: L2-042, L2-041, L2-038
using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Pibbo.Api.AcceptanceTests.Support;
using Pibbo.Infrastructure.Persistence;

namespace Pibbo.Api.AcceptanceTests;

/// <summary>The same service over a real SQLite database, built (or moved forward) by the migrations.</summary>
public sealed class ContentDatabaseTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"pibbo-content-{Guid.NewGuid():N}");
    private readonly PibboApiFactory _factory;

    public ContentDatabaseTests()
    {
        Folders.Copy(PibboApiFactory.FixtureContentRoot, _root);
        _factory = new PibboApiFactory().WithSqlite().WithSetting("Content:Root", _root);
    }

    public void Dispose()
    {
        _factory.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    // #8 Given an empty store, when the backend starts, then the reviewed content pack kept with
    //    the backend is checked and published as release 1.
    [Fact]
    public async Task Given_a_new_database_When_the_service_starts_Then_the_migrations_build_it_and_the_pack_is_release_1()
    {
        var client = _factory.CreateHttpsClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        var manifest = await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"));
        Assert.Equal("1", manifest.GetProperty("contentVersion").GetString());
        var activity = await Json.ReadAsync(await client.GetAsync("/api/v1/activities/count-the-toys"));
        Assert.Equal("teddy", activity.GetProperty("content").GetProperty("toys")[0].GetProperty("name").GetString());
        var lesson = await Json.ReadAsync(await client.GetAsync("/api/v1/lessons/first-sounds"));
        Assert.Equal("count-the-toys", lesson.GetProperty("activities")[0].GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/recordings/numbers/1.wav")).StatusCode);

        using var scope = _factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ContentDbContext>();
        Assert.Empty(await database.Database.GetPendingMigrationsAsync());
        var release = Assert.Single(await database.Releases.ToListAsync());
        Assert.Equal("content-pack", release.PublishedBy);
        Assert.Equal("Fixture content for the acceptance tests.", release.Note);
        Assert.Equal(8, await database.DraftDocuments.CountAsync());
    }

    // #9 Given a store that already holds a release, when the backend starts with a changed pack,
    //    then nothing is published: the store is where content is changed.
    [Fact]
    public async Task Given_a_store_with_a_release_When_the_service_restarts_with_a_changed_pack_Then_nothing_is_published()
    {
        await _factory.CreateHttpsClient().GetAsync("/api/v1/content/manifest");
        var interface_ = Path.Combine(_root, "pack", "documents", "interface.json");
        File.WriteAllText(interface_, File.ReadAllText(interface_).Replace("Choose a game", "Pick a game"));

        using var restarted = _factory.WithWebHostBuilder(_ => { });
        var client = restarted.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var document = await Json.ReadAsync(await client.GetAsync("/api/v1/documents/interface"));

        Assert.Equal("Choose a game", document.GetProperty("content").GetProperty("home").GetProperty("choose").GetString());
        using var scope = restarted.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<ContentDbContext>().Releases.CountAsync());
    }

    // #8 With a pack that fails, nothing is published and /health/ready answers 503.
    [Fact]
    public async Task Given_an_empty_store_and_a_pack_that_fails_When_the_service_starts_Then_nothing_is_published_and_it_is_not_ready()
    {
        var lexicon = Path.Combine(_root, "pack", "documents", "lexicon.json");
        File.WriteAllText(lexicon, File.ReadAllText(lexicon).Replace("\"sounds\": [\"c\", \"a\", \"t\"]", "\"sounds\": [\"d\", \"o\", \"g\"]"));
        var client = _factory.CreateHttpsClient();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
        await ProblemAssert.IsProblemAsync(await client.GetAsync("/api/v1/content/manifest"), HttpStatusCode.ServiceUnavailable);
        Assert.Contains(_factory.Logs.Entries, entry => entry.Message.Contains("rule-word-spelling") && entry.Message.Contains("lexicon:words.cat"));
        using var scope = _factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ContentDbContext>();
        Assert.Equal(0, await database.Releases.CountAsync());
        Assert.Equal(0, await database.DraftDocuments.CountAsync());
    }

    // L2-042 #8, #9 The pack seeds an empty store only: once staff have saved to the draft, a pack
    //    that starts to pass publishes nothing over their work, and they publish it themselves.
    [Fact]
    public async Task Given_a_failing_pack_and_staff_work_in_the_draft_When_the_pack_is_fixed_Then_it_does_not_replace_their_work()
    {
        var lexicon = Path.Combine(_root, "pack", "documents", "lexicon.json");
        var reviewed = File.ReadAllText(lexicon);
        File.WriteAllText(lexicon, reviewed.Replace("\"sounds\": [\"c\", \"a\", \"t\"]", "\"sounds\": [\"d\", \"o\", \"g\"]"));
        var client = _factory.CreateHttpsClient();
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);

        var one = await File.ReadAllBytesAsync(Path.Combine(_root, "assets", "recordings", "numbers", "1.wav"));
        Assert.Equal(HttpStatusCode.Created, (await admin.UploadAsync("/recordings/numbers/1.wav", one)).StatusCode);
        var numbers = System.Text.Json.Nodes.JsonNode.Parse("""{ "numbers": { "1": { "word": "one", "recording": "/recordings/numbers/1.wav" } } }""")!;
        Assert.Equal(HttpStatusCode.Created, (await admin.PutDocumentAsync("numbers", "numbers", numbers)).StatusCode);

        File.WriteAllText(lexicon, reviewed);
        File.SetLastWriteTimeUtc(lexicon, DateTime.UtcNow.AddMinutes(1));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
        var draft = (await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/documents"))).GetProperty("documents");
        var only = Assert.Single(draft.EnumerateArray());
        Assert.Equal("numbers", only.GetProperty("id").GetString());
        Assert.Equal("editor-1", only.GetProperty("savedBy").GetString());
        Assert.Contains(_factory.Logs.Entries, entry => entry.Message.Contains("draft", StringComparison.OrdinalIgnoreCase) && entry.Message.Contains("publish", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(new Uri("/api/v1/admin/releases/1", UriKind.Relative), (await admin.PublishAsync("Started by hand.")).Headers.Location);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        Assert.Equal("1", (await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"))).GetProperty("contentVersion").GetString());
    }

    // L2-041 #1, #5 Each save is all or nothing, and the draft holds exactly what was answered as
    //    saved: on SQLite, where a write is one atomic SaveChanges, many saves at once.
    [Fact]
    public async Task Given_many_new_documents_saved_at_once_When_all_finish_Then_each_is_201_or_409_and_the_draft_holds_exactly_the_201s()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/admin/documents")).StatusCode);
        var ids = Enumerable.Range(1, 12).Select(number => $"count-the-ducks-{number}").ToArray();

        var answers = await Task.WhenAll(ids.Select(async id => (Id: id, (await admin.PutDocumentAsync(id, "count-the-toys", Ducks())).StatusCode)));

        Assert.All(answers, answer => Assert.Contains(answer.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        var listed = (await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/documents"))).GetProperty("documents").EnumerateArray()
            .Select(document => document.GetProperty("id").GetString()!)
            .Where(id => id.StartsWith("count-the-ducks-", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
        Assert.Equal(answers.Where(answer => answer.StatusCode == HttpStatusCode.Created).Select(answer => answer.Id).Order(StringComparer.Ordinal), listed);
    }

    // L2-042 #7 Given two publishes at the same moment, when both finish, then each release holds one
    //    whole draft. Here a restore lands while a publish is reading the draft, between its documents
    //    and its files: the release holds the draft before the restore or after it, never half of each.
    [Fact]
    public async Task Given_a_restore_that_lands_while_a_publish_reads_the_draft_When_both_finish_Then_the_release_holds_one_whole_draft()
    {
        var gate = new BetweenDraftReads();
        using var factory = new PibboApiFactory().WithSqlite().WithSetting("Content:Root", _root)
            .WithServices(services => services.ConfigureDbContext<ContentDbContext>(database => database.AddInterceptors(gate)));
        var admin = factory.CreateAdminClient(AdminTokens.Editor());
        var released = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/1"));
        Assert.Equal(HttpStatusCode.OK, (await admin.UploadAsync("/recordings/words/cat.wav", SampleFiles.Wav(90))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.EditDocumentAsync("interface", body => body["home"]!["title"] = "Hello")).StatusCode);
        var draft = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/export"));

        // While the publish has read the documents and not yet the files, release 1 is restored.
        gate.Arm(() => admin.PostAsync("/api/v1/admin/releases/1/restore", null));
        var published = await admin.PublishAsync();
        Assert.Equal(HttpStatusCode.OK, (await gate.Landed).StatusCode);

        Assert.Equal(HttpStatusCode.Created, published.StatusCode);
        var release = await Json.ReadAsync(await admin.GetAsync("/api/v1/admin/releases/2"));
        var interfaceTag = release.GetProperty("documents").EnumerateArray().Single(document => document.GetProperty("id").GetString() == "interface").GetProperty("eTag").GetString();
        var catHash = release.GetProperty("assets").EnumerateArray().Single(asset => asset.GetProperty("path").GetString() == "/recordings/words/cat.wav").GetProperty("hash").GetString();
        Assert.NotEqual(TagOf(released, "interface"), interfaceTag);
        Assert.Equal(HashOf(draft, "/recordings/words/cat.wav"), catHash);
    }

    private static string? TagOf(JsonElement release, string id) =>
        release.GetProperty("documents").EnumerateArray().Single(document => document.GetProperty("id").GetString() == id).GetProperty("eTag").GetString();

    private static string? HashOf(JsonElement holder, string path) =>
        holder.GetProperty("assets").EnumerateArray().Single(asset => asset.GetProperty("path").GetString() == path).GetProperty("hash").GetString();

    private static System.Text.Json.Nodes.JsonNode Ducks() => System.Text.Json.Nodes.JsonNode.Parse("""
        { "numbers": [2], "roundsPerPlay": 2, "toys": ["duck"], "right": { "text": "Yes!", "say": [{ "slot": "answer" }] }, "hint": { "text": "Again.", "recording": "/recordings/count/yes.wav" } }
        """)!;

    /// <summary>
    /// Once armed, runs a request just before the next read of the library's rows, which in a draft
    /// read comes after its documents. It waits a moment for the request to finish: a read that
    /// holds a snapshot keeps the request's write waiting until the read is done.
    /// </summary>
    private sealed class BetweenDraftReads : DbCommandInterceptor
    {
        private Func<Task<HttpResponseMessage>>? _request;

        public Task<HttpResponseMessage> Landed { get; private set; } = Task.FromException<HttpResponseMessage>(new InvalidOperationException("Not armed."));

        public void Arm(Func<Task<HttpResponseMessage>> request) => _request = request;

        public override async ValueTask<InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command,
            CommandEventData eventData,
            InterceptionResult<System.Data.Common.DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("FROM \"assets\"", StringComparison.Ordinal)
                && !command.CommandText.Contains("WHERE", StringComparison.Ordinal)
                && Interlocked.Exchange(ref _request, null) is { } request)
            {
                Landed = Task.Run(request, CancellationToken.None);
                await Task.WhenAny(Landed, Task.Delay(TimeSpan.FromSeconds(1), CancellationToken.None));
            }

            return result;
        }
    }

    // ADR 0036: a store made by the earlier migrations is migrated forward.
    [Fact]
    public async Task Given_a_database_of_journey_27_When_the_service_starts_Then_it_is_moved_forward_and_the_pack_is_release_1()
    {
        var file = Path.Combine(Path.GetTempPath(), $"pibbo-journey-27-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<ContentDbContext>().UseSqlite($"Data Source={file};Pooling=False").Options;
            await using (var old = new ContentDbContext(options))
            {
                await old.GetService<IMigrator>().MigrateAsync("20261128133135_PublishedBy");
                await old.Database.ExecuteSqlRawAsync(
                    "INSERT INTO content_versions (Id, Version, ETag, PublishedBy) VALUES (1, 'test-1', '\"old\"', 'content-file')");
                await old.Database.ExecuteSqlRawAsync(
                    "INSERT INTO activities (Id, ContentVersionId, Position, ActivityId, \"Group\", Name, Glyph, Recording, Pictures, Recordings) "
                    + "VALUES (1, 1, 0, 'count-the-toys', 'count', 'Count the toys', '1 2 3', '/recordings/home/count-the-toys.wav', '[]', '[]')");
            }

            using var factory = new PibboApiFactory().WithSqliteFile(file).WithSetting("Content:Root", _root);
            var client = factory.CreateHttpsClient();

            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
            Assert.Equal("1", (await Json.ReadAsync(await client.GetAsync("/api/v1/content/manifest"))).GetProperty("contentVersion").GetString());
            await using var moved = new ContentDbContext(options);
            Assert.Empty(await moved.Database.GetPendingMigrationsAsync());
            var tables = await moved.Database.SqlQueryRaw<string>("SELECT name AS \"Value\" FROM sqlite_master WHERE type = 'table'").ToListAsync();
            Assert.DoesNotContain("activities", tables);
            Assert.DoesNotContain("lessons", tables);
            Assert.DoesNotContain("content_versions", tables);
            Assert.Contains("releases", tables);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(file);
        }
    }
}
