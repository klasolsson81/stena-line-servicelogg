using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// The seed gives M/S Nordvind seven combinations that occurred at least twice in 30 days, and M/S Sydvind two.
// Hytt 402 has a fifth problem from 31 days and 8 hours ago (the seed's hour of the day follows the age) that is
// outside the window (AK-3.1.1, AK-3.1.2). The seed cannot tell 30 days from 31, so the exact limit is tested below.
[Collection(DatabaseCollection.Name)]
public class RecurringProblemsControllerTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";

    private static readonly string[] RecurringFields =
        ["category", "count", "lastReportedAt", "location", "openCount", "problemIds"];

    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public async Task Route_manager_sees_the_five_most_common_of_the_seven_combinations_on_a_ship()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Nordvind));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // Wifi däck 8 and Café däck 7 have three each, and Wifi was reported last. Toalett däck 6 and Bildäck have
        // two each and are left out.
        Assert.Equal(
            [
                ("Cabin", "Hytt 7312", 6, 1),
                ("SignageAndWayfinding", "Skylt däck 7", 5, 1),
                ("Cabin", "Hytt 402", 4, 1),
                ("TechnologyAndWifi", "Wifi däck 8", 3, 1),
                ("RestaurantAndShop", "Café däck 7", 3, 1),
            ],
            (await ReadRowsAsync(response)).Select(row =>
                (Text(row, "category"), Text(row, "location"), row["count"]!.GetValue<int>(),
                    row["openCount"]!.GetValue<int>())));
    }

    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public async Task A_ship_with_two_combinations_shows_only_those_two()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Sydvind));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            [("Hytt 5120", 3), ("Butik däck 7", 2)],
            (await ReadRowsAsync(response)).Select(row => (Text(row, "location"), row["count"]!.GetValue<int>())));
    }

    // AK-3.1.1: four problems in the window, one of them closed with Kan inte åtgärdas ombord, and a fifth from 31
    // days and 8 hours ago that is not counted.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task Only_the_problems_of_the_last_30_days_are_counted_and_closed_ones_with_them()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var windowStart = api.Time.GetUtcNow() - TimeSpan.FromDays(30);
        var onTheCabin = await api.QueryDatabaseAsync(db => db.Problems
            .Where(p => p.Ship!.Name == Nordvind && p.Category == ProblemCategory.Cabin && p.Location == "Hytt 402")
            .ToListAsync(TestContext.Current.CancellationToken));
        Assert.Contains(onTheCabin, p => p.Status == ProblemStatus.CannotBeFixedOnboard && p.CreatedAt >= windowStart);
        var outside = onTheCabin.Where(p => p.CreatedAt < windowStart).ToList();
        Assert.Contains(outside, p => p.CreatedAt > windowStart - TimeSpan.FromDays(2));

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Nordvind));

        var row = Assert.Single(await ReadRowsAsync(response), r => Text(r, "location") == "Hytt 402");
        Assert.Equal(4, row["count"]!.GetValue<int>());
        var ids = row["problemIds"]!.AsArray().Select(id => id!.GetValue<Guid>()).ToList();
        Assert.Equal(
            onTheCabin.Where(p => p.CreatedAt >= windowStart).OrderByDescending(p => p.CreatedAt).Select(p => p.Id),
            ids);
        Assert.Empty(ids.Intersect(outside.Select(p => p.Id)));
    }

    // The window starts exactly 30 days before the API's time: a problem created then is counted, and one created a
    // second earlier is not.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task A_problem_from_exactly_30_days_ago_is_counted_and_one_second_older_is_not()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var now = api.Time.GetUtcNow();
        await AddProblemsAsync(api, Sydvind, "Gränstest", now - TimeSpan.FromDays(30), now - TimeSpan.FromDays(1),
            now - TimeSpan.FromDays(30) - TimeSpan.FromSeconds(1));

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Sydvind));

        var row = Assert.Single(await ReadRowsAsync(response), r => Text(r, "location") == "Gränstest");
        Assert.Equal(2, row["count"]!.GetValue<int>());
    }

    // KF-12: the places are compared without the spaces around them and without regard to case.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task Places_that_differ_in_case_and_spaces_around_the_text_are_counted_together()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var now = api.Time.GetUtcNow();
        await AddProblemsAsync(api, Sydvind, "  KAJUTA 9 ", now - TimeSpan.FromDays(3));
        await AddProblemsAsync(api, Sydvind, "kajuta 9", now - TimeSpan.FromDays(2));
        await AddProblemsAsync(api, Sydvind, "Kajuta 9", now - TimeSpan.FromDays(1));

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Sydvind));

        var row = Assert.Single(await ReadRowsAsync(response), r => Text(r, "location") == "Kajuta 9");
        Assert.Equal(3, row["count"]!.GetValue<int>());
    }

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task The_answer_has_the_fields_of_RecurringProblemDto_and_nothing_about_people()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Nordvind));

        var row = (await ReadRowsAsync(response)).First();
        Assert.Equal(RecurringFields.Order(), row.Select(field => field.Key).Order());
    }

    // UC-4.H steg 3: the ids lead to the problems that the combination counts.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task The_problem_ids_of_a_combination_can_be_read_as_problems_on_that_ship_and_combination()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var rows = await ReadRowsAsync(await GetTopFiveAsync(client, await api.ShipIdAsync(Nordvind)));
        var row = rows[0];

        foreach (var id in row["problemIds"]!.AsArray())
        {
            var problem = await client.GetFromJsonAsync<JsonObject>(
                $"/api/problems/{id}", TestContext.Current.CancellationToken);
            Assert.Equal(
                (Nordvind, "Cabin", "hytt 7312"),
                (Text(problem, "unitName"), Text(problem, "category"), Text(problem, "location")!.ToLowerInvariant()));
        }
    }

    // The newest first, so the problem ids and lastReportedAt agree.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task The_last_report_is_the_creation_time_of_the_first_problem_id()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var row = (await ReadRowsAsync(await GetTopFiveAsync(client, await api.ShipIdAsync(Nordvind))))[0];

        var newest = await client.GetFromJsonAsync<JsonObject>(
            $"/api/problems/{row["problemIds"]![0]}", TestContext.Current.CancellationToken);

        Assert.Equal(
            newest!["createdAt"]!.GetValue<DateTimeOffset>(), row["lastReportedAt"]!.GetValue<DateTimeOffset>());
    }

    // AK-3.1.3: when the window has moved past every problem, the answer is an empty list and not an error.
    [Fact]
    [Trait("Krav", "AK-3.1.3")]
    public async Task A_ship_whose_combinations_are_all_older_than_30_days_gives_an_empty_list()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        api.StartServer();
        api.Time.Advance(TimeSpan.FromDays(40));
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Nordvind));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ReadRowsAsync(response));
    }

    [Fact]
    [Trait("Krav", "AK-3.1.3")]
    public async Task A_ship_without_any_problem_gives_an_empty_list()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var shipId = await api.QueryDatabaseAsync(async db =>
        {
            var ship = new Ship { Name = "M/S Nyvind" };
            db.Ships.Add(ship);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return ship.Id;
        });

        var response = await GetTopFiveAsync(client, shipId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ReadRowsAsync(response));
    }

    // A single problem on a ship is not a combination that recurred, even when other ships have recurring ones.
    [Fact]
    [Trait("Krav", "AK-3.1.3")]
    public async Task One_problem_in_a_combination_is_not_recurring()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        await AddProblemsAsync(api, Sydvind, "Ensam plats", api.Time.GetUtcNow() - TimeSpan.FromDays(1));

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Sydvind));

        Assert.DoesNotContain(await ReadRowsAsync(response), row => Text(row, "location") == "Ensam plats");
    }

    // The matrix in docs/06: only the route manager reads the recurring problems. Both ships, both kinds of unit.
    [Theory]
    [InlineData(SeedAccounts.MalinLind)]
    [InlineData(SeedAccounts.HenrikBerg)]
    [InlineData(SeedAccounts.PatrikHolm)]
    [InlineData(SeedAccounts.KarinSjo)]
    [Trait("Krav", "AK-3.1.2")]
    public async Task Staff_and_shift_leaders_get_403(string email)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);

        var response = await GetTopFiveAsync(client, await api.ShipIdAsync(Nordvind));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("Hytt 7312", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Abuse", "MB-3.1")]
    public async Task Without_a_token_the_answer_is_401_and_no_statistics()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shipId = await api.ShipIdAsync(Nordvind);

        var response = await GetTopFiveAsync(api.CreateClient(), shipId);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("Hytt 7312", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    // Malin Lind's token with the role changed to Ruttansvarig and the signature of the original token.
    [Fact]
    [Trait("Abuse", "MB-4.2")]
    public async Task A_staff_token_with_the_role_changed_to_route_manager_gives_401_and_no_statistics()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var shipId = await api.ShipIdAsync(Nordvind);
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", WithRole(token, Roles.RouteManager));

        var response = await GetTopFiveAsync(client, shipId);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("Hytt 7312", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData("?shipId=")]
    [InlineData("?shipId=abc")]
    [InlineData("?shipId=0")]
    [InlineData("?shipId=-1")]
    [InlineData("?shipId=99999999999")]
    [InlineData("?terminalId=1")]
    [Trait("Krav", "AK-3.1.1")]
    public async Task A_missing_or_invalid_shipId_gives_400(string query)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await client.GetAsync("/api/recurring-problems" + query, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!
            ["errors"]!.AsObject();
        Assert.Contains("shipId", errors.Select(error => error.Key), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task A_ship_that_does_not_exist_gives_404()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetTopFiveAsync(client, 99999);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // The problems of a terminal are not a ship's: a terminal's id is also a ship's id, and the answer is the ship's.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task The_problems_of_a_terminal_with_the_same_id_are_not_counted()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var shipId = await api.ShipIdAsync(Nordvind);
        var terminalId = await api.TerminalIdAsync("Terminal Göteborg");
        Assert.Equal(shipId, terminalId);
        await AddTerminalProblemsAsync(api, terminalId, "Terminalens plats", 3);

        var response = await GetTopFiveAsync(client, shipId);

        Assert.DoesNotContain(await ReadRowsAsync(response), row => Text(row, "location") == "Terminalens plats");
    }

    private static Task<HttpResponseMessage> GetTopFiveAsync(HttpClient client, int shipId) =>
        client.GetAsync($"/api/recurring-problems?shipId={shipId}", TestContext.Current.CancellationToken);

    private static async Task<List<JsonObject>> ReadRowsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = await response.Content.ReadFromJsonAsync<JsonArray>(TestContext.Current.CancellationToken);
        return [.. rows!.Select(row => row!.AsObject())];
    }

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();

    // Cabin problems on the ship, one for each time, reported by Malin Lind.
    private static Task AddProblemsAsync(
        ApiFactory api, string shipName, string location, params DateTimeOffset[] createdAt) =>
        api.QueryDatabaseAsync(async db =>
        {
            var ship = await db.Ships.SingleAsync(s => s.Name == shipName, TestContext.Current.CancellationToken);
            var departureId = await db.Departures
                .Where(d => d.ShipId == ship.Id)
                .Select(d => d.Id)
                .FirstAsync(TestContext.Current.CancellationToken);
            var userId = await db.Users
                .Where(u => u.Email == SeedAccounts.MalinLind)
                .Select(u => u.Id)
                .SingleAsync(TestContext.Current.CancellationToken);
            db.Problems.AddRange(createdAt.Select(time => new Problem
            {
                ShipId = ship.Id,
                ReportedDepartureId = departureId,
                Category = ProblemCategory.Cabin,
                Location = location,
                Severity = ProblemSeverity.Low,
                Description = "Testproblem",
                Status = ProblemStatus.Open,
                CreatedById = userId,
                CreatedAt = time,
            }));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return 0;
        });

    private static Task AddTerminalProblemsAsync(ApiFactory api, int terminalId, string location, int count) =>
        api.QueryDatabaseAsync(async db =>
        {
            var userId = await db.Users
                .Where(u => u.Email == SeedAccounts.PatrikHolm)
                .Select(u => u.Id)
                .SingleAsync(TestContext.Current.CancellationToken);
            db.Problems.AddRange(Enumerable.Range(1, count).Select(day => new Problem
            {
                TerminalId = terminalId,
                Category = ProblemCategory.Cabin,
                Location = location,
                Severity = ProblemSeverity.Low,
                Description = "Testproblem",
                Status = ProblemStatus.Open,
                CreatedById = userId,
                CreatedAt = api.Time.GetUtcNow() - TimeSpan.FromDays(day),
            }));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return 0;
        });

    // The token with another role in the payload and the old signature, as an attacker without the key can make it.
    private static string WithRole(string token, string role)
    {
        var parts = token.Split('.');
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!.AsObject();
        payload["role"] = role;
        parts[1] = Base64UrlEncoder.Encode(payload.ToJsonString());
        return string.Join('.', parts);
    }
}
