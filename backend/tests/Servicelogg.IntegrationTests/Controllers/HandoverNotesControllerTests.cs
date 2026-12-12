using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

[Collection(DatabaseCollection.Name)]
public class HandoverNotesControllerTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";
    private const string Gothenburg = "Terminal Göteborg";
    private const string Frederikshavn = "Terminal Frederikshavn";

    // The seed's latest note on M/S Nordvind, written 15 minutes before the current shift began.
    private const string NordvindSeededLatest =
        "Tekniker bokad till hamnuppehållet kl. 14:00. Hytt 7312 är fortfarande ur funktion.";

    private const string NoteText = "Tekniker bokad till hamnuppehållet kl. 14:00";

    private static readonly string[] NoteFields = ["authorName", "createdAt", "id", "text"];

    [Fact]
    [Trait("Krav", "AK-2.2.2")]
    public async Task A_shift_leader_on_a_ship_saves_a_note_that_the_next_shift_sees_first()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        api.Time.Advance(TimeSpan.FromMinutes(10));

        var response = await PostAsync(shiftLeader, Json(NoteText));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/handover-notes/latest", response.Headers.Location?.AbsolutePath);
        var created = await ReadBodyAsync(response);
        Assert.Equal(NoteFields.Order(), created.Select(field => field.Key).Order());
        Assert.Equal(
            (NoteText, "Henrik Berg", api.Time.GetUtcNow()),
            (Text(created, "text"), Text(created, "authorName"), created["createdAt"]!.GetValue<DateTimeOffset>()));

        var nextShift = await api.LoggedInAs(SeedAccounts.MalinLind);
        var latest = await GetLatestAsync(nextShift);

        Assert.Equal(HttpStatusCode.OK, latest.StatusCode);
        Assert.Equal(created.ToJsonString(), (await ReadBodyAsync(latest)).ToJsonString());
    }

    [Fact]
    [Trait("Krav", "AK-2.2.2")]
    public async Task The_latest_note_is_the_newest_one_and_the_older_notes_stay()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var staff = await api.LoggedInAs(SeedAccounts.MalinLind);

        var seeded = await GetLatestAsync(staff);
        var before = await api.CountNotesAsync(Nordvind);
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        api.Time.Advance(TimeSpan.FromMinutes(5));
        await PostAsync(shiftLeader, Json(NoteText));

        Assert.Equal(NordvindSeededLatest, Text(await ReadBodyAsync(seeded), "text"));
        Assert.Equal(NoteText, Text(await ReadBodyAsync(await GetLatestAsync(staff)), "text"));
        Assert.Equal(before + 1, await api.CountNotesAsync(Nordvind));
    }

    [Fact]
    [Trait("Krav", "AK-2.2.3")]
    public async Task A_shift_leader_in_a_terminal_saves_a_note_that_the_terminal_sees()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.KarinSjo);
        api.Time.Advance(TimeSpan.FromMinutes(10));

        var response = await PostAsync(shiftLeader, Json("Skylten är lagad."));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var staff = await api.LoggedInAs(SeedAccounts.PatrikHolm);
        var latest = await ReadBodyAsync(await GetLatestAsync(staff));
        Assert.Equal(("Skylten är lagad.", "Karin Sjö"), (Text(latest, "text"), Text(latest, "authorName")));

        var note = await api.QueryDatabaseAsync(db => db.HandoverNotes
            .Include(n => n.Terminal)
            .OrderByDescending(n => n.CreatedAt)
            .FirstAsync(TestContext.Current.CancellationToken));
        Assert.Equal((Gothenburg, null), (note.Terminal?.Name, note.ShipId));
    }

    [Fact]
    [Trait("Krav", "AK-2.2.2")]
    public async Task The_unit_the_creator_and_the_time_come_from_the_token_and_the_clock_not_from_the_body()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var sydvindId = await api.ShipIdAsync(Sydvind);
        var json = JsonNode.Parse(Json(NoteText))!.AsObject();
        json["shipId"] = sydvindId;
        json["terminalId"] = 1;
        json["createdById"] = "someone-else";
        json["createdAt"] = "2020-01-01T00:00:00Z";
        json["authorName"] = "Någon annan";

        var response = await PostAsync(shiftLeader, json.ToJsonString());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await ReadBodyAsync(response))["id"]!.GetValue<Guid>();
        var note = await api.QueryDatabaseAsync(db => db.HandoverNotes
            .Include(n => n.Ship)
            .Include(n => n.CreatedBy)
            .SingleAsync(n => n.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (Nordvind, null, SeedAccounts.HenrikBerg, api.Time.GetUtcNow()),
            (note.Ship?.Name, note.TerminalId, note.CreatedBy.Email, note.CreatedAt));
    }

    [Theory]
    [Trait("Krav", "AK-2.2.4")]
    [Trait("Abuse", "MB-2.1")]
    [InlineData(SeedAccounts.MalinLind, Nordvind)]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg)]
    public async Task Staff_get_403_and_no_note_is_saved(string email, string unitName)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var before = await api.CountNotesAsync(unitName);

        var response = await PostAsync(client, Json(NoteText));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(before, await api.CountNotesAsync(unitName));
    }

    // The role is checked before the body, so the route manager gets 403 also for a body that is not valid.
    [Theory]
    [Trait("Krav", "AK-2.2.4")]
    [InlineData(NoteText)]
    [InlineData("")]
    public async Task The_route_manager_gets_403_and_no_note_is_saved(string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var before = await api.CountNotesAsync();

        var response = await PostAsync(client, Json(text));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await api.CountNotesAsync());
    }

    [Fact]
    [Trait("Abuse", "MB-3.1")]
    public async Task Without_a_token_both_endpoints_give_401_and_no_note_is_saved()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var before = await api.CountNotesAsync();

        var post = await PostAsync(client, Json(NoteText));
        var get = await GetLatestAsync(client);

        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(before, await api.CountNotesAsync());
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("a", true)]
    public async Task The_text_must_have_a_letter_after_trim(string text, bool saved)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await PostAsync(client, Json(text));

        if (saved)
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        else
        {
            await AssertBadRequestForTextAsync(response);
        }
    }

    [Fact]
    public async Task A_missing_text_gives_400()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await PostAsync(client, "{}");

        await AssertBadRequestForTextAsync(response);
    }

    [Theory]
    [InlineData(1000, HttpStatusCode.Created)]
    [InlineData(1001, HttpStatusCode.BadRequest)]
    public async Task The_text_is_at_most_1000_characters(int length, HttpStatusCode expected)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await PostAsync(client, Json(new string('a', length)));

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
        {
            await AssertBadRequestForTextAsync(response);
        }
    }

    [Fact]
    public async Task The_text_is_saved_without_the_spaces_around_it()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await PostAsync(client, Json($"  {NoteText}  "));

        Assert.Equal(NoteText, Text(await ReadBodyAsync(response), "text"));
    }

    [Theory]
    [Trait("Krav", "AK-2.2.2")]
    [InlineData(SeedAccounts.MalinLind, Nordvind)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.AndersVik, Sydvind)]
    public async Task Staff_and_shift_leaders_on_a_ship_get_the_latest_note_of_their_ship(string email, string ship)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);

        var response = await GetLatestAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(NoteFields.Order(), body.Select(field => field.Key).Order());
        var expected = await api.LatestNoteTextAsync(ship);
        Assert.Equal(expected, Text(body, "text"));
    }

    [Fact]
    [Trait("Krav", "AK-2.2.3")]
    public async Task Staff_in_a_terminal_get_the_latest_note_of_their_terminal()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.PatrikHolm);

        var response = await GetLatestAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(await api.LatestNoteTextAsync(Gothenburg), Text(await ReadBodyAsync(response), "text"));
    }

    [Fact]
    [Trait("Krav", "AK-1.2.3")]
    public async Task A_unit_without_a_note_gives_204()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MetteLund);

        var response = await GetLatestAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await api.CountNotesAsync(Frederikshavn));
    }

    // The ship id in the query is ignored for Personal and Skiftledare: the answer is the one for the unit in the token.
    [Theory]
    [Trait("Abuse", "MB-1.3")]
    [InlineData(SeedAccounts.MalinLind, Nordvind, Sydvind)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind, Sydvind)]
    [InlineData(SeedAccounts.AndersVik, Sydvind, Nordvind)]
    public async Task A_unit_in_the_query_does_not_give_staff_the_note_of_another_unit(
        string email, string ownShip, string otherShip)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var otherId = await api.ShipIdAsync(otherShip);
        var terminalId = await api.TerminalIdAsync(Gothenburg);

        var withShip = await GetLatestAsync(client, $"?shipId={otherId}");
        var withTerminal = await GetLatestAsync(client, $"?terminalId={terminalId}");
        var withBoth = await GetLatestAsync(client, $"?shipId={otherId}&terminalId={terminalId}");
        using var withHeaders = new HttpRequestMessage(HttpMethod.Get, "/api/handover-notes/latest");
        withHeaders.Headers.Add("X-Ship-Id", otherId.ToString(CultureInfo.InvariantCulture));
        withHeaders.Headers.Add("unit_type", "Ship");
        withHeaders.Headers.Add("unit_id", otherId.ToString(CultureInfo.InvariantCulture));
        var withHeader = await client.SendAsync(withHeaders, TestContext.Current.CancellationToken);

        var expected = await api.LatestNoteTextAsync(ownShip);
        foreach (var response in new[] { withShip, withTerminal, withBoth, withHeader })
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(expected, Text(await ReadBodyAsync(response), "text"));
        }
    }

    [Fact]
    [Trait("Abuse", "MB-1.3")]
    public async Task A_unit_in_the_query_gives_a_terminal_without_a_note_204_not_the_note_of_another_unit()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MetteLund);
        var shipId = await api.ShipIdAsync(Nordvind);

        var response = await GetLatestAsync(client, $"?shipId={shipId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    [Trait("Krav", "AK-1.2.2")]
    public async Task The_route_manager_gets_the_note_of_the_chosen_ship_or_terminal()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var shipId = await api.ShipIdAsync(Sydvind);
        var terminalId = await api.TerminalIdAsync(Gothenburg);

        var ship = await GetLatestAsync(client, $"?shipId={shipId}");
        var terminal = await GetLatestAsync(client, $"?terminalId={terminalId}");

        Assert.Equal(await api.LatestNoteTextAsync(Sydvind), Text(await ReadBodyAsync(ship), "text"));
        Assert.Equal(await api.LatestNoteTextAsync(Gothenburg), Text(await ReadBodyAsync(terminal), "text"));
    }

    [Fact]
    [Trait("Krav", "AK-1.2.3")]
    public async Task The_route_manager_gets_204_for_a_chosen_terminal_without_a_note()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var terminalId = await api.TerminalIdAsync(Frederikshavn);

        var response = await GetLatestAsync(client, $"?terminalId={terminalId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?shipId=1&terminalId=1")]
    [InlineData("?shipId=abc")]
    public async Task The_route_manager_must_give_exactly_one_unit(string query)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetLatestAsync(client, query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("?shipId=999999")]
    [InlineData("?terminalId=999999")]
    [InlineData("?shipId=0")]
    public async Task The_route_manager_gets_404_for_a_unit_that_does_not_exist(string query)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetLatestAsync(client, query);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // The ship's open problem from the first departure (AVG-101 in AK-2.2.1) is not copied or moved when the next (AVG-102) becomes the current departure, so any
    // user on the ship still reads the same problem in the list in V-2, under the new departure. The behaviour was
    // there before the handover note and passed before this code was written.
    [Fact]
    [Trait("Krav", "AK-2.2.1")]
    public async Task An_open_problem_stays_in_the_list_when_the_next_departure_becomes_current()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var reporter = await api.LoggedInAs(SeedAccounts.MalinLind);
        var created = await reporter.PostAsync(
            "/api/problems",
            new StringContent(
                """{ "category": "Cabin", "location": "Hytt 412", "severity": "High", "description": "Läcka" }""",
                Encoding.UTF8,
                "application/json"),
            TestContext.Current.CancellationToken);
        var problem = await ReadBodyAsync(created);
        var id = problem["id"]!.GetValue<Guid>();
        var firstDeparture = Text(problem["reportedDeparture"], "code");
        var before = await api.CountProblemsAsync();

        // 10:45 in Stockholm: AVG-101 has arrived and AVG-102 is the ship's current departure.
        api.Time.Advance(TimeSpan.FromHours(2));
        var nextShift = await api.LoggedInAs(SeedAccounts.SaraEk);
        var response = await nextShift.GetAsync("/api/problems", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var overview = await ReadBodyAsync(response);
        Assert.NotEqual(firstDeparture, Text(overview["currentDeparture"], "code"));
        var listed = Assert.Single(overview["problems"]!.AsArray(), p => p!["id"]!.GetValue<Guid>() == id);
        Assert.Equal((firstDeparture, "Open"), (Text(listed!["reportedDeparture"], "code"), Text(listed, "status")));
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    private static string Json(string text) => new JsonObject { ["text"] = text }.ToJsonString();

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string json) =>
        client.PostAsync(
            "/api/handover-notes",
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> GetLatestAsync(HttpClient client, string query = "") =>
        client.GetAsync($"/api/handover-notes/latest{query}", TestContext.Current.CancellationToken);

    private static async Task AssertBadRequestForTextAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await ReadBodyAsync(response))["errors"]!.AsObject().Select(error => error.Key);
        Assert.Contains("text", errors, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();
}

// Looks up the seed's notes by the unit's name, as SeededProblems does for the problems.
internal static class SeededNotes
{
    public static Task<int> CountNotesAsync(this ApiFactory api, string? unitName = null) =>
        api.QueryDatabaseAsync(db => db.HandoverNotes
            .Where(n => unitName == null || n.Ship!.Name == unitName || n.Terminal!.Name == unitName)
            .CountAsync(TestContext.Current.CancellationToken));

    public static Task<string> LatestNoteTextAsync(this ApiFactory api, string unitName) =>
        api.QueryDatabaseAsync(db => db.HandoverNotes
            .Where(n => n.Ship!.Name == unitName || n.Terminal!.Name == unitName)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => n.Text)
            .FirstAsync(TestContext.Current.CancellationToken));
}
