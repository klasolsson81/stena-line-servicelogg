using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;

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
