// Traces to: L2-044
using System.Net;
using System.Text.Json.Nodes;
using Pibbo.Api.AcceptanceTests.Support;

namespace Pibbo.Api.AcceptanceTests;

public sealed class InterfaceTextTests : IDisposable
{
    private readonly PibboApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    // #1 Given the published release, when GET /api/v1/documents/interface is called, then it holds a
    //    text for every key the frontend's contract names, grouped by the screen or part that shows it.
    [Fact]
    [Trait("Category", "Critical")]
    public async Task Given_the_published_release_When_the_interface_text_is_asked_for_Then_every_key_is_there_grouped_by_screen()
    {
        var response = await _factory.CreateHttpsClient().GetAsync("/api/v1/documents/interface");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = (await Json.ReadAsync(response)).GetProperty("content");
        Assert.Equal("Pibbo", content.GetProperty("home").GetProperty("title").GetString());
        Assert.Equal("Choose a game", content.GetProperty("home").GetProperty("choose").GetString());
        Assert.Equal("Listen", content.GetProperty("round").GetProperty("listen").GetString());
    }

    // #2 Given an interface document without a key its kind requires, when saved, then 400 names the
    //    key and the draft is unchanged.
    [Fact]
    public async Task Given_interface_text_without_a_key_its_kind_requires_When_saved_Then_400_names_the_key()
    {
        var admin = _factory.CreateAdminClient(AdminTokens.Editor());
        var (body, eTag) = await admin.ReadDocumentAsync("interface");
        body["round"]!.AsObject().Remove("listen");

        var response = await admin.PutDocumentAsync("interface", "interface", body, eTag);

        var problem = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Equal(["interface:round.listen field-missing"], AdminCalls.Problems(problem));
        Assert.Equal(eTag, (await admin.ReadDocumentAsync("interface")).ETag);
    }

    // #3 Given a composed line, when served, then it is one text with named slots and the recordings
    //    that speak its parts, in order; the frontend fills the slots and decides nothing about the wording.
    [Fact]
    public async Task Given_a_composed_line_When_served_Then_it_is_one_text_with_slots_and_what_speaks_each_part_in_order()
    {
        var activity = await Json.ReadAsync(await _factory.CreateHttpsClient().GetAsync("/api/v1/activities/count-the-toys"));

        var right = activity.GetProperty("content").GetProperty("right");
        Assert.Equal("Yes! {answer} toys.", right.GetProperty("text").GetString());
        var say = right.GetProperty("say").EnumerateArray().ToArray();
        Assert.Equal("/recordings/count/yes.wav", say[0].GetProperty("recording").GetString());
        Assert.Equal("answer", say[1].GetProperty("slot").GetString());
        Assert.Equal(2, say.Length);
    }

    // #4 Given the numbers document, when served, then each number an activity can say has its
    //    numeral, its word and its recording, so no path of a recording is built in code.
    [Fact]
    public async Task Given_the_numbers_document_When_served_Then_each_number_has_its_word_and_recording()
    {
        var client = _factory.CreateHttpsClient();

        var numbers = (await Json.ReadAsync(await client.GetAsync("/api/v1/documents/numbers"))).GetProperty("content").GetProperty("numbers");
        var said = (await Json.ReadAsync(await client.GetAsync("/api/v1/activities/count-the-toys"))).GetProperty("numbers");

        Assert.Equal("four", numbers.GetProperty("4").GetProperty("word").GetString());
        Assert.Equal("/recordings/numbers/4.wav", numbers.GetProperty("4").GetProperty("recording").GetString());
        foreach (var number in said.EnumerateObject())
        {
            Assert.Equal(numbers.GetProperty(number.Name).GetProperty("word").GetString(), number.Value.GetProperty("word").GetString());
            Assert.Equal(numbers.GetProperty(number.Name).GetProperty("recording").GetString(), number.Value.GetProperty("recording").GetString());
        }
    }
}
