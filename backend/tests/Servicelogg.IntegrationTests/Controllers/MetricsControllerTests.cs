using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

[Collection(DatabaseCollection.Name)]
public class MetricsControllerTests(PostgresFixture postgres)
{
    private const string Path = "/api/metrics";

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task The_route_manager_gets_the_measures_counted_over_the_problems_of_the_last_30_days()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var since = ApiFactory.StartTime.AddDays(-30);
        var logged = await api.QueryDatabaseAsync(db =>
            db.Problems.CountAsync(p => p.CreatedAt >= since, TestContext.Current.CancellationToken));

        var response = await client.GetAsync(Path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var metrics = (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;
        var fixedWithinShift = metrics["fixedWithinShift"]!;
        Assert.True(logged > 0);
        Assert.Equal(logged, (int)fixedWithinShift["total"]!);
        Assert.False((bool)fixedWithinShift["noDataYet"]!);
        Assert.InRange((double)fixedWithinShift["percent"]!, 0, 100);
        Assert.False((bool)metrics["highOpenOverShift"]!["noDataYet"]!);
    }

    // The answer for no problems is a field of its own, so that a client never shows it as 0 %.
    [Fact]
    [Trait("Krav", "M-1")]
    public async Task Without_problems_the_answer_is_no_data_yet_and_the_percent_is_null()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        await api.QueryDatabaseAsync(db => db.Problems.ExecuteDeleteAsync(TestContext.Current.CancellationToken));

        var response = await client.GetAsync(Path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var metrics = (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;
        foreach (var name in new[] { "fixedWithinShift", "highOpenOverShift" })
        {
            Assert.True((bool)metrics[name]!["noDataYet"]!);
            Assert.Null(metrics[name]!["percent"]);
        }
    }

    // The real repository and the real database decide what is in the period, so the edge of it is tested here: a
    // problem logged exactly 30 days ago counts, and one logged a microsecond earlier, the smallest step that the
    // database keeps, does not.
    [Fact]
    [Trait("Krav", "M-1")]
    public async Task The_period_starts_exactly_30_days_before_now_and_the_counts_follow_the_stored_problems()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var now = ApiFactory.StartTime;
        var start = now.AddDays(-30);
        var twoDaysAgo = now.AddDays(-2);
        await api.QueryDatabaseAsync(async db =>
        {
            await db.Problems.ExecuteDeleteAsync(TestContext.Current.CancellationToken);
            var ship = await db.Ships.FirstAsync(TestContext.Current.CancellationToken);
            var terminal = await db.Terminals.FirstAsync(TestContext.Current.CancellationToken);
            var departures = await db.Departures
                .Where(d => d.ShipId == ship.Id)
                .OrderBy(d => d.ArrivesAt)
                .ToListAsync(TestContext.Current.CancellationToken);
            var current = departures.First(d => d.ArrivesAt > now);
            var earlier = departures.Last(d => d.ArrivesAt <= now);
            var user = await db.Users.FirstAsync(TestContext.Current.CancellationToken);

            Problem Logged(ProblemSeverity severity, DateTimeOffset createdAt, bool onShip, Departure? reportedOn) =>
                new()
                {
                    ShipId = onShip ? ship.Id : null,
                    TerminalId = onShip ? null : terminal.Id,
                    ReportedDepartureId = reportedOn?.Id,
                    Category = ProblemCategory.Cabin,
                    Location = "Hytt 412",
                    Severity = severity,
                    Description = "Trasig läslampa",
                    Status = ProblemStatus.Open,
                    CreatedById = user.Id,
                    CreatedAt = createdAt,
                };

            var onTheEdge = Logged(ProblemSeverity.Medium, start, onShip: true, reportedOn: current);
            var justBefore = Logged(ProblemSeverity.Medium, start.AddTicks(-10), onShip: true, reportedOn: current);
            var fixedInTheShift = Logged(ProblemSeverity.Medium, twoDaysAgo, onShip: true, reportedOn: current);
            var fixedLater = Logged(ProblemSeverity.Medium, twoDaysAgo, onShip: true, reportedOn: earlier);
            var highFixedInTheShift = Logged(ProblemSeverity.High, twoDaysAgo, onShip: false, reportedOn: null);
            var highOpenOverTheShift = Logged(ProblemSeverity.High, twoDaysAgo, onShip: true, reportedOn: earlier);
            onTheEdge.Close(ProblemStatus.Fixed, "Åtgärdat", user.Id, start.AddHours(1), current.Id);
            justBefore.Close(ProblemStatus.Fixed, "Åtgärdat", user.Id, start.AddHours(1), current.Id);
            fixedInTheShift.Close(ProblemStatus.Fixed, "Åtgärdat", user.Id, twoDaysAgo.AddHours(1), current.Id);
            fixedLater.Close(ProblemStatus.Fixed, "Åtgärdat", user.Id, twoDaysAgo.AddHours(1), current.Id);
            highFixedInTheShift.Close(ProblemStatus.Fixed, "Åtgärdat", user.Id, twoDaysAgo.AddHours(1), null);
            db.Problems.AddRange(
                onTheEdge, justBefore, fixedInTheShift, fixedLater, highFixedInTheShift, highOpenOverTheShift);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return 0;
        });

        var response = await client.GetAsync(Path, TestContext.Current.CancellationToken);

        var metrics = (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;
        Assert.Equal(
            (3, 5, 1, 2),
            (
                (int)metrics["fixedWithinShift"]!["count"]!,
                (int)metrics["fixedWithinShift"]!["total"]!,
                (int)metrics["highOpenOverShift"]!["count"]!,
                (int)metrics["highOpenOverShift"]!["total"]!));
    }

    // The measures follow up the whole route, so they belong to the route manager (docs/06).
    [Theory]
    [Trait("Krav", "M-1")]
    [InlineData(SeedAccounts.MalinLind)]
    [InlineData(SeedAccounts.HenrikBerg)]
    [InlineData(SeedAccounts.PatrikHolm)]
    [InlineData(SeedAccounts.KarinSjo)]
    public async Task Staff_and_shift_leaders_get_403(string email)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var routeManager = await api.LoggedInAs(SeedAccounts.EvaNyman);
        Assert.Equal(
            HttpStatusCode.OK, (await routeManager.GetAsync(Path, TestContext.Current.CancellationToken)).StatusCode);
        var client = await api.LoggedInAs(email);

        var response = await client.GetAsync(Path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task Without_a_token_the_answer_is_401()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await api.CreateClient().GetAsync(Path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
