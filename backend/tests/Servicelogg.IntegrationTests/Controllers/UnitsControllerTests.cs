using System.Net;
using System.Net.Http.Json;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Dtos;

namespace Servicelogg.IntegrationTests.Controllers;

[Collection(DatabaseCollection.Name)]
public class UnitsControllerTests(PostgresFixture postgres)
{
    [Fact]
    [Trait("Krav", "AK-1.2.2")]
    public async Task The_route_manager_gets_all_ships_and_terminals_sorted_by_name()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var ships = await ReadUnitsAsync(client, "/api/ships");
        var terminals = await ReadUnitsAsync(client, "/api/terminals");

        Assert.Equal(
            [
                new UnitDto(await api.ShipIdAsync("M/S Nordvind"), "M/S Nordvind"),
                new UnitDto(await api.ShipIdAsync("M/S Sydvind"), "M/S Sydvind"),
            ],
            ships);
        Assert.Equal(
            [
                new UnitDto(await api.TerminalIdAsync("Terminal Frederikshavn"), "Terminal Frederikshavn"),
                new UnitDto(await api.TerminalIdAsync("Terminal Göteborg"), "Terminal Göteborg"),
            ],
            terminals);
    }

    // Staff and shift leaders see only their own unit, so they have nothing to choose between (#33).
    [Theory]
    [InlineData(SeedAccounts.MalinLind, "/api/ships")]
    [InlineData(SeedAccounts.HenrikBerg, "/api/ships")]
    [InlineData(SeedAccounts.PatrikHolm, "/api/terminals")]
    [InlineData(SeedAccounts.KarinSjo, "/api/terminals")]
    public async Task Staff_and_shift_leaders_get_403(string email, string path)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var routeManager = await api.LoggedInAs(SeedAccounts.EvaNyman);
        Assert.Equal(
            HttpStatusCode.OK, (await routeManager.GetAsync(path, TestContext.Current.CancellationToken)).StatusCode);
        var client = await api.LoggedInAs(email);

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/ships")]
    [InlineData("/api/terminals")]
    public async Task Without_a_token_the_answer_is_401(string path)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await api.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<UnitDto[]> ReadUnitsAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<UnitDto[]>(TestContext.Current.CancellationToken))!;
    }
}
