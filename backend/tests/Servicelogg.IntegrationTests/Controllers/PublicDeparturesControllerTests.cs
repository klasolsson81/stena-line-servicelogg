using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;

namespace Servicelogg.IntegrationTests.Controllers;

// US-3.4: a visitor without an account reads the departures of the day and their messages on the public page.
[Collection(DatabaseCollection.Name)]
public class PublicDeparturesControllerTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";

    private static readonly string[] DepartureFields = ["arrivesAt", "departsAt", "from", "id", "shipName", "to"];

    private static readonly string[] DetailFields =
        ["arrivesAt", "departsAt", "from", "id", "messages", "shipName", "to"];

    private static readonly string[] MessageFields = ["publishedAt", "text"];

    [Fact]
    [Trait("Krav", "AK-3.4.1")]
    public async Task A_visitor_without_a_token_gets_the_departures_of_the_day_in_Stockholm()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();

        var response = await visitor.GetAsync("/api/public/departures", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var departures = await ReadArrayAsync(response);

        // 16 November in Stockholm: each ship sails four times, from 07:30 to 22:30.
        Assert.Equal(8, departures.Count);
        Assert.All(departures, d => Assert.Equal(DepartureFields, d!.AsObject().Select(f => f.Key).Order()));
        var times = departures.Select(d => d!["departsAt"]!.GetValue<DateTimeOffset>()).ToList();
        Assert.Equal(times.Order(), times);
        var stockholm = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
        Assert.All(times, t => Assert.Equal(
            new DateOnly(2026, 11, 16), DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(t, stockholm).DateTime)));
        Assert.Equal(
            new string?[] { Nordvind, Sydvind },
            departures.Select(d => Text(d, "shipName")).Distinct().Order());
    }

    // The visitor picks one departure and then another on the same day (UC-6.A2).
    [Fact]
    [Trait("Krav", "AK-3.4.1")]
    public async Task A_visitor_reads_the_messages_of_one_departure_and_then_of_another_on_the_same_day()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();
        var nordvind = await api.CurrentDepartureIdAsync(Nordvind);
        var sydvind = await api.CurrentDepartureIdAsync(Sydvind);

        var first = await GetDetailAsync(visitor, nordvind);
        var second = await GetDetailAsync(visitor, sydvind);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var nordvindDetail = await ReadBodyAsync(first);
        Assert.Equal(DetailFields, nordvindDetail.Select(f => f.Key).Order());
        Assert.Equal((nordvind, Nordvind), (nordvindDetail["id"]!.GetValue<int>(), Text(nordvindDetail, "shipName")));

        // The seed has three messages on M/S Nordvind's current departure, one of them hidden, and one on
        // M/S Sydvind's.
        Assert.Equal(
            new string?[]
            {
                "Wifi i loungen på däck 8 fungerar inte just nu.",
                "Restaurangen på däck 7 stänger 30 minuter tidigare i dag.",
            },
            MessageTexts(nordvindDetail));
        Assert.Equal(
            new string?[] { "Kortbetalning i butiken på däck 7 kan krångla under resan." },
            MessageTexts(await ReadBodyAsync(second)));
    }

    // No ids of messages and nothing about the staff: no author, no user id and no hidden flag (docs/06, DTO:er).
    [Fact]
    [Trait("Krav", "AK-3.4.1")]
    public async Task A_public_message_has_only_its_text_and_when_it_was_published()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);

        var response = await GetDetailAsync(visitor, departureId);

        var messages = (await ReadBodyAsync(response))["messages"]!.AsArray();
        Assert.NotEmpty(messages);
        Assert.All(messages, m => Assert.Equal(MessageFields, m!.AsObject().Select(f => f.Key).Order()));
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("Henrik", body, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Krav", "AK-3.4.2")]
    public async Task A_departure_without_messages_gives_200_with_an_empty_list()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();
        var later = await api.DepartureIdNextToAsync(Nordvind, 1);

        var response = await GetDetailAsync(visitor, later);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await ReadBodyAsync(response))["messages"]!.AsArray());
    }

    [Fact]
    [Trait("Krav", "AK-3.4.3")]
    public async Task A_departure_that_does_not_exist_gives_404()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();

        var response = await visitor.GetAsync("/api/public/departures/999999", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // The public route has no {departureId:int}: a path that no route matches falls under the fallback policy and gives
    // a visitor 401, so an id that is not a number gets 400 here instead (docs/06).
    [Theory]
    [Trait("Krav", "AK-3.4.3")]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("99999999999")]
    public async Task A_departure_id_that_is_not_a_whole_number_gives_400_not_401(string id)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();

        var response = await visitor.GetAsync($"/api/public/departures/{id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // Only the two public reads are open. Everything else stays behind the fallback policy (UC-6.F2).
    [Theory]
    [Trait("Krav", "AK-3.4.4")]
    [Trait("Abuse", "MB-3.1")]
    [InlineData("GET", "/api/problems")]
    [InlineData("GET", "/api/departures")]
    [InlineData("GET", "/api/handover-notes/latest")]
    [InlineData("GET", "/api/archive")]
    [InlineData("POST", "/api/public/departures")]
    [InlineData("GET", "/api/public")]
    [InlineData("GET", "/api/public/departures/1/messages")]
    public async Task A_visitor_without_a_token_gets_401_from_everything_but_the_public_reads(
        string method, string path)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();

        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        var response = await visitor.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    [Trait("Krav", "AK-3.4.4")]
    public async Task A_visitor_cannot_publish_a_message_without_a_token()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var visitor = api.CreateClient();
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var before = await api.CountMessagesAsync();

        var response = await PostMessageAsync(visitor, departureId, "Gratis kaffe");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, await api.CountMessagesAsync());
    }

    // Every role may read the public page too (docs/06, behörighetsmatrisen), with or without a token.
    [Fact]
    [Trait("Krav", "AK-3.4.1")]
    public async Task A_logged_in_user_reads_the_public_page_like_a_visitor()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var staff = await api.LoggedInAs(SeedAccounts.MalinLind);
        var departureId = await api.CurrentDepartureIdAsync(Sydvind);

        var list = await staff.GetAsync("/api/public/departures", TestContext.Current.CancellationToken);
        var detail = await GetDetailAsync(staff, departureId);

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
    }

    // The message that the shift leader publishes shows on the public page, and it is gone when it is hidden.
    [Fact]
    [Trait("Krav", "AK-3.3.1")]
    [Trait("Krav", "AK-3.3.2")]
    public async Task A_published_message_shows_on_the_public_page_until_it_is_hidden()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var visitor = api.CreateClient();
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        api.Time.Advance(TimeSpan.FromMinutes(1));

        var created = await PostMessageAsync(shiftLeader, departureId, "Butiken stänger kl. 20.");
        var location = created.Headers.Location!.OriginalString;
        var shown = await ReadBodyAsync(await visitor.GetAsync(location, TestContext.Current.CancellationToken));
        var id = (await created.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!["id"]!
            .GetValue<Guid>();
        await shiftLeader.PostAsync(
            $"/api/departures/{departureId}/messages/{id}/hide", null, TestContext.Current.CancellationToken);
        var afterHide = await ReadBodyAsync(await GetDetailAsync(visitor, departureId));

        var newest = shown["messages"]!.AsArray()[0]!;
        Assert.Equal(
            ("Butiken stänger kl. 20.", api.Time.GetUtcNow()),
            (Text(newest, "text"), newest["publishedAt"]!.GetValue<DateTimeOffset>()));
        Assert.DoesNotContain("Butiken stänger kl. 20.", MessageTexts(afterHide));
    }

    [Fact]
    [Trait("Abuse", "MB-5.1")]
    public async Task A_message_with_a_script_is_returned_unchanged_as_a_json_string()
    {
        const string script = "<script>alert(1)</script>";
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var visitor = api.CreateClient();
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        api.Time.Advance(TimeSpan.FromMinutes(1));

        var created = await PostMessageAsync(shiftLeader, departureId, script);
        var response = await GetDetailAsync(visitor, departureId);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(script, MessageTexts(await ReadBodyAsync(response))[0]);
        var stored = await api.QueryDatabaseAsync(db => db.PassengerMessages
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => m.Text)
            .FirstAsync(TestContext.Current.CancellationToken));
        Assert.Equal(script, stored);
    }

    private static Task<HttpResponseMessage> GetDetailAsync(HttpClient client, int departureId) =>
        client.GetAsync($"/api/public/departures/{departureId}", TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> PostMessageAsync(HttpClient client, int departureId, string text) =>
        client.PostAsync(
            $"/api/departures/{departureId}/messages",
            new StringContent(new JsonObject { ["text"] = text }.ToJsonString(), Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static string?[] MessageTexts(JsonObject detail) =>
        [.. detail["messages"]!.AsArray().Select(m => Text(m, "text"))];

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;

    private static async Task<JsonArray> ReadArrayAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonArray>(TestContext.Current.CancellationToken))!;

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();
}
