using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Servicelogg.IntegrationTests.Setup;

// In production the client's address is read from Cloudflare's CF-Connecting-IP, which Cloudflare always writes with
// one address of its own, and not from X-Forwarded-For (#152, F-5 in #17). Both limits are counted on it.
[Collection(DatabaseCollection.Name)]
public class ClientAddressHeaderTests(PostgresFixture postgres)
{
    private const int Limit = 3;

    private const string Header = "CF-Connecting-IP";

    private const string Departures = "/api/public/departures";

    private const string Login = "/api/auth/login";

    private const string LoginJson = """{ "email": "ingen.alls@servicelogg.test", "password": "Fel-losenord-123" }""";

    // Addresses for documentation.
    private const string ClientA = "203.0.113.10";
    private const string ClientB = "203.0.113.20";

    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    // The public page (MB-3.2, MB-3.3) and login (MB-4.1) have a trait each, so that every test counts for its own story.
    public static IEnumerable<TheoryDataRow<string>> Paths =>
    [
        new TheoryDataRow<string>(Departures).WithTrait("Abuse", "MB-3.2").WithTrait("Abuse", "MB-3.3"),
        new TheoryDataRow<string>(Login).WithTrait("Abuse", "MB-4.1"),
    ];

    [Theory]
    [MemberData(nameof(Paths))]
    public async Task Calls_with_the_same_cf_connecting_ip_share_the_limit_whatever_x_forwarded_for_says(string path)
    {
        await using var api = WithHeader(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        for (var call = 1; call <= Limit; call++)
        {
            Assert.NotEqual(
                HttpStatusCode.TooManyRequests,
                (await SendAsync(client, path, ClientA, $"192.0.2.{call}")).StatusCode);
        }

        var response = await SendAsync(client, path, ClientA, $"192.0.2.{Limit + 1}");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(Paths))]
    public async Task Another_cf_connecting_ip_has_a_limit_of_its_own(string path)
    {
        await using var api = WithHeader(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        for (var call = 1; call <= Limit; call++)
        {
            await SendAsync(client, path, ClientA);
        }

        var clientA = await SendAsync(client, path, ClientA);
        var clientB = await SendAsync(client, path, ClientB);

        Assert.Equal(HttpStatusCode.TooManyRequests, clientA.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, clientB.StatusCode);
    }

    // Without CF-Connecting-IP every call counts on the address of the connection, so a new X-Forwarded-For in each call
    // gives no new limit.
    [Theory]
    [MemberData(nameof(Paths))]
    public async Task An_own_x_forwarded_for_gives_no_limit_of_its_own(string path)
    {
        await using var api = WithHeader(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        for (var call = 1; call <= Limit; call++)
        {
            await SendAsync(client, path, null, $"192.0.2.{call}");
        }

        var response = await SendAsync(client, path, null, $"192.0.2.{Limit + 1}");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    // The API runs as Production at Render, so the setting there is what the limits count on (docs/drift.md).
    [Fact]
    public void Production_reads_the_client_address_from_cf_connecting_ip()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "appsettings.Production.json");
        var settings = JsonNode.Parse(File.ReadAllText(file));

        Assert.Equal(Header, settings?["ForwardedHeaders"]?["ForwardedForHeaderName"]?.GetValue<string>());
    }

    private static ApiFactory WithHeader(string database) => new(database)
    {
        Settings =
        {
            ["ForwardedHeaders:ForwardedForHeaderName"] = Header,
            ["RateLimit:Public:PermitLimit"] = Limit.ToString(CultureInfo.InvariantCulture),
            ["RateLimit:Public:Window"] = Window.ToString(),
            ["RateLimit:Auth:PermitLimit"] = Limit.ToString(CultureInfo.InvariantCulture),
            ["RateLimit:Auth:Window"] = Window.ToString(),
        },
    };

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, string path, string? connectingIp, string? forwardedFor = null)
    {
        using var request = path == Login
            ? new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = new StringContent(LoginJson, Encoding.UTF8, "application/json"),
            }
            : new HttpRequestMessage(HttpMethod.Get, path);
        if (connectingIp is not null)
        {
            request.Headers.TryAddWithoutValidation(Header, connectingIp);
        }

        if (forwardedFor is not null)
        {
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
