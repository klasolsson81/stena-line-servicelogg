using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Servicelogg.IntegrationTests.Setup;

// The limit public on the page for passengers, the only part of the API that answers without a token (#57). Like the
// limit on login (#45), it counts the window on the real clock, so the window is an hour.
[Collection(DatabaseCollection.Name)]
public class PublicRateLimitTests(PostgresFixture postgres)
{
    private const int Limit = 3;

    private const string Departures = "/api/public/departures";

    // Addresses for documentation, as in RateLimitSetupTests: the client and the Cloudflare in front of Render.
    private const string Cloudflare = "198.51.100.1";
    private const string ClientA = "203.0.113.10";
    private const string ClientB = "203.0.113.20";

    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    [Fact]
    [Trait("Abuse", "MB-3.2")]
    public async Task The_call_after_the_limit_gets_429_with_retry_after_and_the_calls_before_it_200()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var call = 1; call <= Limit; call++)
        {
            statuses.Add((await GetAsync(client, Departures)).StatusCode);
        }

        var response = await GetAsync(client, Departures);

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(Window, response.Headers.RetryAfter?.Delta);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        Assert.Equal(429, problem!["status"]?.GetValue<int>());
    }

    // The list and the detail share the limit, so a client cannot get more calls by asking for departures one by one.
    [Fact]
    [Trait("Abuse", "MB-3.2")]
    public async Task The_list_and_the_detail_share_the_limit()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var departureId = await api.CurrentDepartureIdAsync("M/S Nordvind");
        for (var call = 1; call <= Limit; call++)
        {
            var path = call % 2 == 0 ? Departures : $"{Departures}/{departureId}";
            Assert.Equal(HttpStatusCode.OK, (await GetAsync(client, path)).StatusCode);
        }

        var response = await GetAsync(client, $"{Departures}/{departureId}");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    // The client writes a new X-Forwarded-For for each call. The addresses that the proxies add come after it.
    [Fact]
    [Trait("Abuse", "MB-3.3")]
    public async Task A_client_that_changes_its_own_x_forwarded_for_still_gets_429_after_the_limit()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var statuses = new List<HttpStatusCode>();

        for (var call = 1; call <= Limit + 1; call++)
        {
            statuses.Add((await GetAsync(client, Departures, $"192.0.2.{call}, {ClientA}, {Cloudflare}")).StatusCode);
        }

        Assert.Equal([.. Enumerable.Repeat(HttpStatusCode.OK, Limit), HttpStatusCode.TooManyRequests], statuses);
    }

    // Counted for everyone together, the limit would let one client close the page for every passenger. Both clients
    // come through the same Cloudflare address, so the limit has to be counted on the address that Cloudflare added.
    [Fact]
    [Trait("Abuse", "MB-3.3")]
    public async Task Another_client_behind_the_same_proxies_has_a_limit_of_its_own()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        for (var call = 1; call <= Limit; call++)
        {
            await GetAsync(client, Departures, $"{ClientA}, {Cloudflare}");
        }

        var clientA = await GetAsync(client, Departures, $"{ClientA}, {Cloudflare}");
        var clientB = await GetAsync(client, Departures, $"{ClientB}, {Cloudflare}");

        Assert.Equal(HttpStatusCode.TooManyRequests, clientA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, clientB.StatusCode);
    }

    // The limits are counted apart: a passenger over the public limit can still log in, and the other way round.
    [Fact]
    public async Task The_public_limit_and_the_limit_on_login_are_counted_apart()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        for (var call = 1; call <= Limit + 1; call++)
        {
            await GetAsync(client, Departures);
        }

        var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "ingen.alls@servicelogg.test", password = "Fel-losenord-123" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    // A limit or a window of zero would close the page for every passenger.
    [Theory]
    [InlineData("RateLimit:Public:PermitLimit", "0")]
    [InlineData("RateLimit:Public:Window", "00:00:00")]
    public async Task The_api_stops_before_the_database_with_a_setting_that_breaks_the_limit(
        string setting, string value)
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var api = new ApiFactory(database) { Settings = { [setting] = value } };

        var exception = Assert.Throws<OptionsValidationException>(api.StartServer);
        Assert.Contains(setting, exception.Message);
        Assert.Equal(0, await PostgresFixture.CountTablesAsync(database));
    }

    private static ApiFactory WithLimit(string database) => new(database)
    {
        Settings =
        {
            ["RateLimit:Public:PermitLimit"] = Limit.ToString(CultureInfo.InvariantCulture),
            ["RateLimit:Public:Window"] = Window.ToString(),
        },
    };

    private static async Task<HttpResponseMessage> GetAsync(
        HttpClient client, string path, string? forwardedFor = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (forwardedFor is not null)
        {
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
