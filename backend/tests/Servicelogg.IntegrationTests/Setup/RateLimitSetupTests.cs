using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Setup;

// The limit auth on login, refresh and logout (#45). The rate limiter counts the window on the real clock, not on
// FakeTimeProvider, so the window is an hour, so that it never turns over in a test.
[Collection(DatabaseCollection.Name)]
public class RateLimitSetupTests(PostgresFixture postgres)
{
    // Below the five failures that lock an account, so that only the limit can stop the right password.
    private const int Limit = 3;

    private const string Login = "/api/auth/login";
    private const string WrongPassword = "Fel-losenord-123";

    // Render has Cloudflare in front of its own proxy. Cloudflare adds the client's address to X-Forwarded-For, and
    // Render's proxy adds Cloudflare's. Addresses for documentation stand in for them.
    private const string Cloudflare = "198.51.100.1";
    private const string ClientA = "203.0.113.10";
    private const string ClientB = "203.0.113.20";

    // A body that login, refresh and logout all read. Each of them ignores the fields it does not know.
    private const string AuthJson =
        """{ "email": "ingen.alls@servicelogg.test", "password": "Fel-losenord-123", "refreshToken": "okand" }""";

    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    private static readonly string[] AuthPaths = [Login, "/api/auth/refresh", "/api/auth/logout"];

    // The call over the limit never reaches the password check, so it can neither give a token nor be counted.
    [Fact]
    [Trait("Abuse", "MB-4.1")]
    public async Task After_the_limit_of_failed_logins_the_right_password_gets_429_and_no_token()
    {
        var hasher = new CountingPasswordHasher();
        await using var api = WithLimit(await postgres.CreateDatabaseAsync(), hasher);
        var client = api.CreateClient();
        for (var attempt = 1; attempt <= Limit; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, WrongPassword)).StatusCode);
        }

        var checksBefore = hasher.VerifyCalls;

        var response = await LoginAsync(client, SeedAccounts.Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("accessToken", body);
        Assert.DoesNotContain("refreshToken", body);
        Assert.Equal(checksBefore, hasher.VerifyCalls);
        Assert.Equal(0, await api.QueryDatabaseAsync(db =>
            db.RefreshTokens.CountAsync(TestContext.Current.CancellationToken)));
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/refresh")]
    [InlineData("/api/auth/logout")]
    public async Task The_call_after_the_limit_gets_429_with_retry_after_as_problem_details(string path)
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await UseUpTheLimitAsync(client, path);

        var response = await PostAsync(client, path);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(Window, response.Headers.RetryAfter?.Delta);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        Assert.Equal(429, problem!["status"]?.GetValue<int>());
        Assert.False(string.IsNullOrWhiteSpace(problem["title"]?.GetValue<string>()));
    }

    // A client that moves between the endpoints gets no more calls than one that stays on login.
    [Fact]
    public async Task Login_refresh_and_logout_share_the_limit()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var call = 0; call < Limit; call++)
        {
            statuses.Add((await PostAsync(client, AuthPaths[call % AuthPaths.Length])).StatusCode);
        }

        var response = await PostAsync(client, Login);

        Assert.DoesNotContain(HttpStatusCode.TooManyRequests, statuses);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    // The client writes a new X-Forwarded-For for each call. The addresses that the proxies add come after it.
    [Fact]
    [Trait("Abuse", "MB-4.1")]
    public async Task A_client_that_changes_its_own_x_forwarded_for_still_gets_429_after_the_limit()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var statuses = new List<HttpStatusCode>();

        for (var call = 1; call <= Limit + 1; call++)
        {
            var forwardedFor = $"192.0.2.{call}, {ClientA}, {Cloudflare}";
            statuses.Add((await PostAsync(client, Login, forwardedFor)).StatusCode);
        }

        Assert.Equal(
            [.. Enumerable.Repeat(HttpStatusCode.Unauthorized, Limit), HttpStatusCode.TooManyRequests], statuses);
    }

    // Counted for everyone together, the limit would let one client close the login for the whole staff. Both clients
    // come through the same Cloudflare address, so the limit has to be counted on the address that Cloudflare added.
    [Fact]
    public async Task Another_client_behind_the_same_proxies_has_a_limit_of_its_own()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await UseUpTheLimitAsync(client, Login, $"{ClientA}, {Cloudflare}");

        var clientA = await PostAsync(client, Login, $"{ClientA}, {Cloudflare}");
        var clientB = await PostAsync(client, Login, $"{ClientB}, {Cloudflare}");

        Assert.Equal(HttpStatusCode.TooManyRequests, clientA.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, clientB.StatusCode);
    }

    [Theory]
    [InlineData("/health", HttpStatusCode.OK)]
    [InlineData("/api/problems/00000000-0000-0000-0000-000000000001", HttpStatusCode.Unauthorized)]
    public async Task An_endpoint_without_the_policy_answers_a_client_over_the_limit_as_usual(
        string path, HttpStatusCode expected)
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await UseUpTheLimitAsync(client, Login);
        var overTheLimit = await PostAsync(client, Login);
        var statuses = new List<HttpStatusCode>();

        for (var call = 1; call <= Limit + 1; call++)
        {
            statuses.Add((await client.GetAsync(path, TestContext.Current.CancellationToken)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, overTheLimit.StatusCode);
        Assert.All(statuses, status => Assert.Equal(expected, status));
    }

    // The frontend has its own message for 429 (#43), but the browser only lets it read an answer with the CORS header.
    [Fact]
    public async Task The_429_has_the_cors_header_so_that_the_frontend_can_read_it()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await UseUpTheLimitAsync(client, Login);

        var response = await PostAsync(client, Login, origin: ApiFactory.FrontendOrigin);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(
            [ApiFactory.FrontendOrigin], response.Headers.GetValues(HeaderNames.AccessControlAllowOrigin));
    }

    // The browser sends a preflight before the frontend's POST with JSON. A preflight that counted would halve the
    // logins a client gets.
    [Fact]
    public async Task Preflights_from_the_frontend_are_not_counted()
    {
        await using var api = WithLimit(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var statuses = new List<HttpStatusCode>();

        for (var call = 1; call <= Limit; call++)
        {
            statuses.Add((await PreflightAsync(client, Login)).StatusCode);
        }

        for (var call = 1; call <= Limit; call++)
        {
            statuses.Add((await PostAsync(client, Login, origin: ApiFactory.FrontendOrigin)).StatusCode);
        }

        Assert.Equal(
            [
                .. Enumerable.Repeat(HttpStatusCode.NoContent, Limit),
                .. Enumerable.Repeat(HttpStatusCode.Unauthorized, Limit),
            ],
            statuses);
    }

    // A limit or a window of zero would stop every login. A forward limit of zero would count every client on the
    // address of Render's proxy, so that one client could stop the logins of all. ForwardedHeaders_Enabled, which
    // ASPNETCORE_FORWARDEDHEADERS_ENABLED sets, makes the host read X-Forwarded-For before Program.cs does, so that
    // Program.cs reads the address that the client wrote itself. A header name of only spaces would read no address.
    [Theory]
    [InlineData("RateLimit:Auth:PermitLimit", "0")]
    [InlineData("RateLimit:Auth:Window", "00:00:00")]
    [InlineData("ForwardedHeaders:ForwardLimit", "0")]
    [InlineData("ForwardedHeaders_Enabled", "true")]
    [InlineData("ForwardedHeaders:ForwardedForHeaderName", " ")]
    public async Task The_api_stops_before_the_database_with_a_setting_that_breaks_the_limit(
        string setting, string value)
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var api = new ApiFactory(database) { Settings = { [setting] = value } };

        var exception = Assert.Throws<OptionsValidationException>(api.StartServer);
        Assert.Contains(setting, exception.Message);
        Assert.Equal(0, await PostgresFixture.CountTablesAsync(database));
    }

    private static ApiFactory WithLimit(string database, IPasswordHasher<AppUser>? hasher = null) => new(database)
    {
        Settings =
        {
            ["RateLimit:Auth:PermitLimit"] = Limit.ToString(CultureInfo.InvariantCulture),
            ["RateLimit:Auth:Window"] = Window.ToString(),
        },
        TestServices = services =>
        {
            if (hasher is not null)
            {
                services.Replace(ServiceDescriptor.Singleton(hasher));
            }
        },
    };

    // The calls up to the limit are answered as usual.
    private static async Task UseUpTheLimitAsync(HttpClient client, string path, string? forwardedFor = null)
    {
        for (var call = 1; call <= Limit; call++)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await PostAsync(client, path, forwardedFor)).StatusCode);
        }
    }

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client, string path, string? forwardedFor = null, string? origin = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new StringContent(AuthJson, Encoding.UTF8, "application/json"),
        };
        if (forwardedFor is not null)
        {
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
        }

        if (origin is not null)
        {
            request.Headers.Add(HeaderNames.Origin, origin);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<HttpResponseMessage> PreflightAsync(HttpClient client, string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add(HeaderNames.Origin, ApiFactory.FrontendOrigin);
        request.Headers.Add(HeaderNames.AccessControlRequestMethod, "POST");
        request.Headers.Add(HeaderNames.AccessControlRequestHeaders, "content-type");
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password) =>
        client.PostAsJsonAsync(
            Login, new { email = SeedAccounts.MalinLind, password }, TestContext.Current.CancellationToken);
}
