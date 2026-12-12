using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// POST /api/problems/{id}/close (US-2.1): the shift leader closes an open problem on the unit with a status and a
// note. A closed problem is the archive, and nothing is deleted.
[Collection(DatabaseCollection.Name)]
public class ProblemsControllerCloseTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";
    private const string Gothenburg = "Terminal Göteborg";

    private const string CreateJson =
        """{ "category": "Cabin", "location": "Hytt 412", "severity": "Medium", "description": "Trasig läslampa" }""";

    private const string FixedJson = """{ "status": "Fixed", "closingNote": "Bytt trasig säkring" }""";

    private const string CannotBeFixedJson =
        """{ "status": "CannotBeFixedOnboard", "closingNote": "Kräver extern elektriker" }""";

    [Fact]
    [Trait("Krav", "AK-2.1.1")]
    public async Task The_shift_leader_closes_the_problem_with_the_note_the_time_and_the_shift_leaders_id()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await CloseAsync(henrik, id, FixedJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var now = api.Time.GetUtcNow();
        var henrikId = await UserIdAsync(api, SeedAccounts.HenrikBerg);
        var closed = await FindAsync(api, id);
        Assert.Equal(
            (ProblemStatus.Fixed, "Bytt trasig säkring", henrikId, now, TimeSpan.Zero),
            (closed.Status, closed.ClosingNote, closed.ClosedById, closed.ClosedAt, closed.ClosedAt?.Offset));
        var body = await ReadBodyAsync(response);
        Assert.Equal(
            (id, "Fixed", "Bytt trasig säkring", await DisplayNameAsync(api, SeedAccounts.HenrikBerg), now, false),
            (body["id"]!.GetValue<Guid>(), Text(body, "status"), Text(body, "closingNote"),
                Text(body, "closedByName"), body["closedAt"]?.GetValue<DateTimeOffset>(),
                body["canEdit"]?.GetValue<bool>()));
    }

    // The open problems on the unit are what staff and shift leaders see (V-2), so a closed problem gives them 404.
    // The route manager finds it in the archive.
    [Fact]
    [Trait("Krav", "AK-2.1.1")]
    public async Task A_closed_problem_leaves_the_open_problems_and_is_in_the_archive()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        Assert.Equal(HttpStatusCode.OK, (await CloseAsync(henrik, id, FixedJson)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(henrik, id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(malin, id)).StatusCode);
        var eva = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var archived = await GetAsync(eva, id);
        Assert.Equal(HttpStatusCode.OK, archived.StatusCode);
        Assert.Equal("Fixed", Text(await ReadBodyAsync(archived), "status"));
    }

    // The problem is reported on the crossing that arrives at 10:45, and closed when the next departure is current.
    [Fact]
    [Trait("Krav", "AK-2.1.1")]
    public async Task On_a_ship_the_problem_is_resolved_on_the_departure_that_is_current_when_it_is_closed()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        api.Time.Advance(TimeSpan.FromHours(2));
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await CloseAsync(henrik, id, FixedJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var closed = await FindAsync(api, id);
        var current = await CurrentDepartureIdAsync(api, Nordvind);
        Assert.NotEqual(closed.ReportedDepartureId, current);
        Assert.Equal(current, closed.ResolvedDepartureId);
        var resolved = (await ReadBodyAsync(response))["resolvedDeparture"];
        Assert.Equal(current, resolved?["id"]?.GetValue<int>());
    }

    // Cannot be fixed onboard is a closed status too, also in a terminal, where the problem has no departure.
    [Theory]
    [Trait("Krav", "AK-2.1.2")]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    public async Task Cannot_be_fixed_onboard_closes_the_problem(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Open);

        var response = await CloseAsync(client, id, CannotBeFixedJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("CannotBeFixedOnboard", Text(await ReadBodyAsync(response), "status"));
        var closed = await FindAsync(api, id);
        Assert.Equal(
            (ProblemStatus.CannotBeFixedOnboard, "Kräver extern elektriker", unit == Nordvind),
            (closed.Status, closed.ClosingNote, closed.ResolvedDepartureId is not null));
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(client, id)).StatusCode);
    }

    // The note is trimmed, as the fields of the form are, and may then be 500 characters.
    [Fact]
    public async Task The_note_is_saved_without_the_spaces_around_it()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        var note = new string('a', 500);

        var response = await CloseAsync(henrik, id, CloseJson("Fixed", $"  {note} \n"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(note, (await FindAsync(api, id)).ClosingNote);
    }

    // A null value means that the note is left out of the JSON.
    [Theory]
    [Trait("Krav", "AK-2.1.3")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \t\n ")]
    [InlineData(null)]
    public async Task A_note_that_is_empty_or_only_blanks_gives_400_and_the_problem_stays_open(string? note)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);

        var response = await CloseAsync(henrik, id, CloseJson("Fixed", note));

        await AssertFieldErrorAsync(response, "closingNote");
        await AssertOpenAsync(api, id);
    }

    [Fact]
    public async Task A_note_over_500_characters_gives_400()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);

        var response = await CloseAsync(henrik, id, CloseJson("Fixed", new string('a', 501)));

        await AssertFieldErrorAsync(response, "closingNote");
        await AssertOpenAsync(api, id);
    }

    // Open is not a closed status, and a number or an unknown name is not a status. Null leaves the status out.
    [Theory]
    [InlineData("\"Open\"")]
    [InlineData("\"Closed\"")]
    [InlineData("1")]
    [InlineData(null)]
    public async Task A_status_that_is_not_fixed_or_cannot_be_fixed_onboard_gives_400(string? status)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        var json = JsonNode.Parse(FixedJson)!.AsObject();
        json.Remove("status");
        if (status is not null)
        {
            json["status"] = JsonNode.Parse(status);
        }

        var response = await CloseAsync(henrik, id, json.ToJsonString());

        await AssertFieldErrorAsync(response, "status");
        await AssertOpenAsync(api, id);
    }

    // The role is checked before the body, so staff get 403 also for a body that is not valid.
    [Theory]
    [Trait("Krav", "AK-2.1.4")]
    [Trait("Abuse", "MB-2.1")]
    [InlineData(SeedAccounts.MalinLind, Nordvind, FixedJson)]
    [InlineData(SeedAccounts.MalinLind, Nordvind, "{}")]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg, FixedJson)]
    public async Task Staff_get_403_and_the_problem_stays_open(string email, string unit, string json)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Open);

        var response = await CloseAsync(client, id, json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        await AssertOpenAsync(api, id);
    }

    [Fact]
    public async Task The_route_manager_gets_403_and_the_problem_stays_open()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var eva = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);

        var response = await CloseAsync(eva, id, FixedJson);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertOpenAsync(api, id);
    }

    // Nothing is deleted (KF-6): there is no DELETE for a problem, whatever the role.
    [Theory]
    [Trait("Krav", "AK-2.1.4")]
    [InlineData(SeedAccounts.MalinLind, Nordvind)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    [InlineData(SeedAccounts.EvaNyman, Nordvind)]
    public async Task Delete_gives_405_for_every_role_and_the_problem_is_kept(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Open);
        var count = await api.CountProblemsAsync();

        var response = await client.DeleteAsync($"/api/problems/{id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal(count, await api.CountProblemsAsync());
        await AssertOpenAsync(api, id);
    }

    // The answer is the same as for a problem that does not exist, so it does not tell that the problem is there.
    [Theory]
    [Trait("Abuse", "MB-1.2")]
    [InlineData(SeedAccounts.HenrikBerg, Sydvind)]
    [InlineData(SeedAccounts.HenrikBerg, Gothenburg)]
    [InlineData(SeedAccounts.KarinSjo, Nordvind)]
    public async Task A_problem_on_another_unit_gives_the_same_404_as_one_that_does_not_exist_and_stays_open(
        string email, string otherUnit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(otherUnit, ProblemStatus.Open);

        var response = await CloseAsync(client, id, FixedJson);

        await AssertSameNotFoundAsUnknownAsync(client, response);
        await AssertOpenAsync(api, id);
    }

    // A closed problem is not closed again, so the first closer, time and note stay (UC-4.F1).
    [Theory]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    public async Task A_closed_problem_gives_404_and_stays_as_it_was_closed(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Fixed);
        var before = await FindAsync(api, id);

        var response = await CloseAsync(client, id, CannotBeFixedJson);

        await AssertSameNotFoundAsUnknownAsync(client, response);
        var after = await FindAsync(api, id);
        Assert.Equal(
            (ProblemStatus.Fixed, before.ClosingNote, before.ClosedById, before.ClosedAt),
            (after.Status, after.ClosingNote, after.ClosedById, after.ClosedAt));
    }

    // Two shift leaders may close the same problem at once. The one that saves last finds no open problem, so the first
    // closer, time and note stay.
    [Fact]
    public async Task A_problem_that_someone_else_closes_meanwhile_gives_404_and_keeps_the_first_close()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = ClosedBetweenReadAndWrite.Use,
        };
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);

        var response = await CloseAsync(henrik, id, CannotBeFixedJson);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var after = await FindAsync(api, id);
        Assert.Equal(
            (ProblemStatus.Fixed, ClosedBetweenReadAndWrite.ClosingNote, (string?)null),
            (after.Status, after.ClosingNote, after.ClosedById));
    }

    // The seed has departures 90 days ahead. After them a ship has no current departure to resolve the problem on,
    // but a terminal needs none.
    [Theory]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind, HttpStatusCode.Conflict)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg, HttpStatusCode.OK)]
    public async Task Without_a_current_departure_a_ship_gets_409_but_a_terminal_closes_the_problem(
        string email, string unit, HttpStatusCode expected)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        api.StartServer();
        api.Time.Advance(TimeSpan.FromDays(DepartureSchedule.DaysAhead + 1));
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Open);

        var response = await CloseAsync(client, id, FixedJson);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Conflict)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            await AssertOpenAsync(api, id);
        }
    }

    // The status and the note are all that the client sets. The closer, the time and the departure come from the
    // token and the clock (MB-2.3).
    [Fact]
    [Trait("Abuse", "MB-2.3")]
    public async Task Fields_that_the_client_may_not_set_are_ignored_when_a_problem_is_closed()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        var before = await FindAsync(api, id);
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var evaNyman = await UserIdAsync(api, SeedAccounts.EvaNyman);
        var json = JsonNode.Parse(FixedJson)!.AsObject();
        json["closedById"] = evaNyman;
        json["closedAt"] = "2020-01-02T00:00:00Z";
        json["resolvedDepartureId"] = 1;
        json["createdById"] = evaNyman;
        json["location"] = "Hytt 999";
        json["shipId"] = await api.ShipIdAsync(Sydvind);

        var response = await CloseAsync(henrik, id, json.ToJsonString());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await FindAsync(api, id);
        Assert.Equal(
            (await UserIdAsync(api, SeedAccounts.HenrikBerg), api.Time.GetUtcNow(), before.ReportedDepartureId),
            (after.ClosedById, after.ClosedAt, after.ResolvedDepartureId));
        Assert.Equal(
            (before.CreatedById, before.Location, before.ShipId),
            (after.CreatedById, after.Location, after.ShipId));
    }

    [Theory]
    [InlineData("6f1c2b0e-3d4a-4f5b-8c6d-7e8f9a0b1c2d")]
    [InlineData("abc")]
    public async Task An_id_that_does_not_exist_or_is_not_a_guid_gives_404(string id)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await henrik.PostAsync(
            $"/api/problems/{id}/close",
            new StringContent(FixedJson, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<Guid> CreateAsync(HttpClient client)
    {
        var response = await client.PostAsync(
            "/api/problems",
            new StringContent(CreateJson, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await ReadBodyAsync(response))["id"]!.GetValue<Guid>();
    }

    // A close request with the status, and with the note or without it when the note is null.
    private static string CloseJson(string status, string? note)
    {
        var json = new JsonObject { ["status"] = status };
        if (note is not null)
        {
            json["closingNote"] = note;
        }

        return json.ToJsonString();
    }

    private static Task<Problem> FindAsync(ApiFactory api, Guid id) =>
        api.QueryDatabaseAsync(db => db.Problems.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));

    // As the API finds the current departure: the ship's first departure that has not arrived.
    private static Task<int> CurrentDepartureIdAsync(ApiFactory api, string ship)
    {
        var now = api.Time.GetUtcNow();
        return api.QueryDatabaseAsync(db => db.Departures
            .Where(d => d.Ship.Name == ship && d.ArrivesAt > now)
            .OrderBy(d => d.ArrivesAt)
            .Select(d => d.Id)
            .FirstAsync(TestContext.Current.CancellationToken));
    }

    private static async Task AssertOpenAsync(ApiFactory api, Guid id)
    {
        var problem = await FindAsync(api, id);
        Assert.Equal(
            (ProblemStatus.Open, null, null, null, null),
            (problem.Status, problem.ClosingNote, problem.ClosedById, problem.ClosedAt, problem.ResolvedDepartureId));
    }

    private static async Task AssertFieldErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await ReadBodyAsync(response))["errors"]!.AsObject()
            .Select(error => error.Key.Replace("$.", "", StringComparison.Ordinal));
        Assert.Contains(field, errors, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task AssertSameNotFoundAsUnknownAsync(HttpClient client, HttpResponseMessage response)
    {
        var unknown = await CloseAsync(client, Guid.NewGuid(), FixedJson);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(await Problems.WithoutTraceIdAsync(unknown), await Problems.WithoutTraceIdAsync(response));
    }

    private static Task<HttpResponseMessage> CloseAsync(HttpClient client, Guid id, string json) =>
        client.PostAsync(
            $"/api/problems/{id}/close",
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, Guid id) =>
        client.GetAsync($"/api/problems/{id}", TestContext.Current.CancellationToken);

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();

    private static Task<string> UserIdAsync(ApiFactory api, string email) =>
        api.QueryDatabaseAsync(db => db.Users
            .Where(u => u.Email == email)
            .Select(u => u.Id)
            .SingleAsync(TestContext.Current.CancellationToken));

    private static Task<string> DisplayNameAsync(ApiFactory api, string email) =>
        api.QueryDatabaseAsync(db => db.Users
            .Where(u => u.Email == email)
            .Select(u => u.DisplayName)
            .SingleAsync(TestContext.Current.CancellationToken));
}
