using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// GET /api/problems: the open problems on a unit, for the overview V-2 (US-1.2).
[Collection(DatabaseCollection.Name)]
public class OpenProblemsTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";
    private const string Gothenburg = "Terminal Göteborg";
    private const string Frederikshavn = "Terminal Frederikshavn";

    // The seed's current departure of M/S Nordvind at ApiFactory.StartTime, 09:00 in Stockholm.
    private const string NordvindCurrentDeparture = "AVG-261116-N1";

    // The example in AK-1.2.1. The seed's open problems on M/S Nordvind are taken away first, so that the list has
    // only these three. The closed ones stay and must not be listed.
    [Fact]
    [Trait("Krav", "AK-1.2.1")]
    public async Task Staff_on_the_ship_get_high_first_then_medium_and_low()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        await DeleteOpenProblemsAsync(api, Nordvind);
        var low = await AddOpenProblemAsync(api, ProblemSeverity.Low, "08:00");
        var high = await AddOpenProblemAsync(api, ProblemSeverity.High, "09:00");
        var medium = await AddOpenProblemAsync(api, ProblemSeverity.Medium, "08:30");

        var response = await GetAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal([high, medium, low], Ids(body));
        Assert.Equal(["High", "Medium", "Low"], body["problems"]!.AsArray().Select(p => Text(p, "severity")));
    }

    // Every account on a unit gets the unit's open problems, sorted as in AK-1.2.1, and nothing from another unit
    // or among the closed ones. The seed has several problems with the same severity on each unit.
    [Theory]
    [Trait("Krav", "AK-1.2.1")]
    [Trait("Krav", "AK-1.2.3")]
    [InlineData(SeedAccounts.MalinLind, Nordvind)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.AndersVik, Sydvind)]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    [InlineData(SeedAccounts.MetteLund, Frederikshavn)]
    public async Task Staff_and_shift_leaders_get_the_open_problems_on_their_own_unit_only(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);

        var response = await GetAsync(client);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(unit, Text(body, "unitName"));
        Assert.Equal(await ExpectedIdsAsync(api, unit), Ids(body));
        Assert.All(
            body["problems"]!.AsArray(),
            p => Assert.Equal(("Open", unit), (Text(p, "status"), Text(p, "unitName"))));
    }

    // The unit comes from the token. A unit in the query or a header gives the same answer as none (#33).
    [Theory]
    [Trait("Abuse", "MB-1.3")]
    [Trait("Krav", "AK-1.2.3")]
    [InlineData(SeedAccounts.MalinLind)]
    [InlineData(SeedAccounts.HenrikBerg)]
    public async Task A_unit_in_the_query_or_a_header_gives_staff_their_own_unit(string email)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var sydvind = await api.ShipIdAsync(Sydvind);
        var gothenburg = await api.TerminalIdAsync(Gothenburg);
        var ownResponse = await GetAsync(client);
        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);
        var own = await ownResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(await ExpectedIdsAsync(api, Nordvind), Ids(JsonNode.Parse(own)!.AsObject()));

        foreach (var query in new[]
                 {
                     $"?shipId={sydvind}", $"?terminalId={gothenburg}", $"?shipId={sydvind}&terminalId={gothenburg}",
                     $"?unit_id={sydvind}&unit_type=Ship",
                 })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/problems{query}");
            request.Headers.Add("X-Ship-Id", sydvind.ToString(CultureInfo.InvariantCulture));
            request.Headers.Add("unit_type", "Ship");
            request.Headers.Add("unit_id", sydvind.ToString(CultureInfo.InvariantCulture));

            var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(own, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }
    }

    [Theory]
    [Trait("Krav", "AK-1.2.2")]
    [InlineData(Nordvind)]
    [InlineData(Sydvind)]
    [InlineData(Gothenburg)]
    [InlineData(Frederikshavn)]
    public async Task The_route_manager_gets_the_open_problems_on_the_chosen_ship_or_terminal(string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var query = unit.StartsWith("M/S", StringComparison.Ordinal)
            ? $"?shipId={await api.ShipIdAsync(unit)}"
            : $"?terminalId={await api.TerminalIdAsync(unit)}";

        var response = await GetAsync(client, query);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(unit, Text(body, "unitName"));
        Assert.Equal(await ExpectedIdsAsync(api, unit), Ids(body));
    }

    [Theory]
    [InlineData("")]
    [InlineData("?shipId=1&terminalId=1")]
    [InlineData("?shipId=abc")]
    public async Task The_route_manager_must_choose_exactly_one_unit(string query)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetAsync(client, query);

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
        var sydvind = await GetAsync(client, $"?shipId={await api.ShipIdAsync(Sydvind)}");
        Assert.Equal(HttpStatusCode.OK, sydvind.StatusCode);

        var response = await GetAsync(client, query);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // The header of V-2 shows the ship's current departure. A terminal has none.
    [Fact]
    public async Task A_ship_has_its_current_departure_and_a_terminal_none()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var onShip = await api.LoggedInAs(SeedAccounts.MalinLind);
        var inTerminal = await api.LoggedInAs(SeedAccounts.PatrikHolm);

        var shipResponse = await GetAsync(onShip);
        var terminalResponse = await GetAsync(inTerminal);

        Assert.Equal(
            (HttpStatusCode.OK, HttpStatusCode.OK), (shipResponse.StatusCode, terminalResponse.StatusCode));
        var ship = await ReadBodyAsync(shipResponse);
        var terminal = await ReadBodyAsync(terminalResponse);

        Assert.Equal(
            ("Ship", NordvindCurrentDeparture), (Text(ship, "unitType"), Text(ship["currentDeparture"], "code")));
        Assert.Equal(
            ("Terminal Göteborg", "Terminal Frederikshavn"),
            (Text(ship["currentDeparture"], "from"), Text(ship["currentDeparture"], "to")));
        Assert.Equal("Terminal", Text(terminal, "unitType"));
        Assert.Null(terminal["currentDeparture"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?shipId=1")]
    public async Task Without_a_token_the_answer_is_401(string query)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await GetAsync(api.CreateClient(), query);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // A high problem logged on the current departure is flagged when the ship's next departure is current, in the
    // list and in the problem itself. A medium problem from the same departure is not.
    [Fact]
    [Trait("Krav", "AK-2.3.1")]
    public async Task On_a_ship_a_high_problem_is_flagged_when_the_next_departure_is_current()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        await DeleteOpenProblemsAsync(api, Nordvind);
        var high = await AddOpenProblemAsync(api, ProblemSeverity.High, "08:30");
        await AddOpenProblemAsync(api, ProblemSeverity.Medium, "08:45");
        var during = await GetAsync(await api.LoggedInAs(SeedAccounts.HenrikBerg));

        api.Time.Advance(await UntilCurrentDepartureArrivesAsync(api));
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var after = await GetAsync(henrik);
        var single = await henrik.GetAsync($"/api/problems/{high}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, during.StatusCode);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        Assert.Equal(HttpStatusCode.OK, single.StatusCode);
        Assert.Equal([false, false], Flags(await ReadBodyAsync(during)));
        Assert.Equal([true, false], Flags(await ReadBodyAsync(after)));
        Assert.True((await ReadBodyAsync(single))["isFlagged"]?.GetValue<bool>());
    }

    // Logged at 08:00:00 in Stockholm: not flagged at 15:59:59, flagged at 16:00:00.
    [Theory]
    [Trait("Krav", "AK-2.3.2")]
    [InlineData("15:59:59", false)]
    [InlineData("16:00:00", true)]
    public async Task In_a_terminal_a_high_problem_is_flagged_from_eight_hours_after_it_was_logged(
        string stockholmTime, bool flagged)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        await DeleteOpenProblemsAsync(api, Gothenburg);
        await AddHighProblemInGothenburgAsync(api, "08:00:00");

        // ApiFactory.StartTime is 09:00 in Stockholm.
        api.Time.Advance(TimeSpan.Parse(stockholmTime, CultureInfo.InvariantCulture) - TimeSpan.FromHours(9));
        var response = await GetAsync(await api.LoggedInAs(SeedAccounts.KarinSjo));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([flagged], Flags(await ReadBodyAsync(response)));
    }

    // The open problems on the unit in the order of AK-1.2.1, computed here from the database.
    private static async Task<List<Guid>> ExpectedIdsAsync(ApiFactory api, string unit)
    {
        var open = await api.QueryDatabaseAsync(db => db.Problems
            .Where(p => (p.Ship!.Name == unit || p.Terminal!.Name == unit) && p.Status == ProblemStatus.Open)
            .Select(p => new { p.Id, p.Severity, p.CreatedAt })
            .ToListAsync(TestContext.Current.CancellationToken));
        Assert.NotEmpty(open);
        return open.OrderByDescending(p => p.Severity).ThenBy(p => p.CreatedAt).Select(p => p.Id).ToList();
    }

    private static Task DeleteOpenProblemsAsync(ApiFactory api, string unit) =>
        api.QueryDatabaseAsync(db => db.Problems
            .Where(p => (p.Ship!.Name == unit || p.Terminal!.Name == unit) && p.Status == ProblemStatus.Open)
            .ExecuteDeleteAsync(TestContext.Current.CancellationToken));

    // An open problem on M/S Nordvind's current departure, logged by Malin Lind at the time in Stockholm that day.
    private static Task<Guid> AddOpenProblemAsync(ApiFactory api, ProblemSeverity severity, string stockholmTime) =>
        api.QueryDatabaseAsync(async db =>
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var start = api.Time.GetUtcNow();
            var nordvind = await db.Ships.SingleAsync(s => s.Name == Nordvind, cancellationToken);
            var departure = await db.Departures
                .Where(d => d.ShipId == nordvind.Id && d.ArrivesAt > start)
                .OrderBy(d => d.ArrivesAt)
                .FirstAsync(cancellationToken);
            var malin = await db.Users.SingleAsync(u => u.Email == SeedAccounts.MalinLind, cancellationToken);
            var problem = new Problem
            {
                ShipId = nordvind.Id,
                ReportedDepartureId = departure.Id,
                Category = ProblemCategory.Cabin,
                Location = $"Hytt {stockholmTime}",
                Severity = severity,
                Description = "Ett problem i AK-1.2.1",
                Status = ProblemStatus.Open,
                CreatedById = malin.Id,
                // ApiFactory.StartTime is 09:00 in Stockholm.
                CreatedAt = start + TimeSpan.Parse(stockholmTime, CultureInfo.InvariantCulture) - TimeSpan.FromHours(9),
            };
            db.Problems.Add(problem);
            await db.SaveChangesAsync(cancellationToken);
            return problem.Id;
        });

    // From now until M/S Nordvind's current departure arrives, when the next departure becomes current.
    private static async Task<TimeSpan> UntilCurrentDepartureArrivesAsync(ApiFactory api)
    {
        var now = api.Time.GetUtcNow();
        var arrivesAt = await api.QueryDatabaseAsync(db => db.Departures
            .Where(d => d.Ship.Name == Nordvind && d.ArrivesAt > now)
            .OrderBy(d => d.ArrivesAt)
            .Select(d => d.ArrivesAt)
            .FirstAsync(TestContext.Current.CancellationToken));
        return arrivesAt - now;
    }

    // An open problem with High in Terminal Göteborg, logged by Patrik Holm at the time in Stockholm that day.
    private static Task<Guid> AddHighProblemInGothenburgAsync(ApiFactory api, string stockholmTime) =>
        api.QueryDatabaseAsync(async db =>
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var gothenburg = await db.Terminals.SingleAsync(t => t.Name == Gothenburg, cancellationToken);
            var patrik = await db.Users.SingleAsync(u => u.Email == SeedAccounts.PatrikHolm, cancellationToken);
            var problem = new Problem
            {
                TerminalId = gothenburg.Id,
                Category = ProblemCategory.SignageAndWayfinding,
                Location = "Incheckningen",
                Severity = ProblemSeverity.High,
                Description = "Ett problem i AK-2.3.2",
                Status = ProblemStatus.Open,
                CreatedById = patrik.Id,
                CreatedAt = api.Time.GetUtcNow()
                    + TimeSpan.Parse(stockholmTime, CultureInfo.InvariantCulture) - TimeSpan.FromHours(9),
            };
            db.Problems.Add(problem);
            await db.SaveChangesAsync(cancellationToken);
            return problem.Id;
        });

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, string query = "") =>
        client.GetAsync($"/api/problems{query}", TestContext.Current.CancellationToken);

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;

    private static List<Guid> Ids(JsonObject body) =>
        body["problems"]!.AsArray().Select(p => p!["id"]!.GetValue<Guid>()).ToList();

    private static List<bool> Flags(JsonObject body) =>
        body["problems"]!.AsArray().Select(p => p!["isFlagged"]!.GetValue<bool>()).ToList();

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();
}
