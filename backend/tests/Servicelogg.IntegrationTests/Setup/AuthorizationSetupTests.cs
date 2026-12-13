using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;

namespace Servicelogg.IntegrationTests.Setup;

// 401 comes before everything else: without a valid token no endpoint but the open ones reads, checks or saves
// anything, and an invalid token is rejected, never a 500 (#42).
[Collection(DatabaseCollection.Name)]
public class AuthorizationSetupTests(PostgresFixture postgres)
{
    private const string ValidJson =
        """{ "category": "Cabin", "location": "Hytt 412", "severity": "Medium", "description": "Trasig läslampa" }""";

    // The endpoints that answer without a token: login and /health from #42, refresh and logout from #44, and the
    // public page for passengers from #85 (AK-3.4.4). A new endpoint gives 401 until it is added here on purpose.
    private static readonly string[] OpenEndpoints =
    [
        "GET /health",
        "HEAD /health",
        "POST /api/auth/login",
        "POST /api/auth/refresh",
        "POST /api/auth/logout",
        "GET /api/public/departures",
        "GET /api/public/departures/{departureId}",
    ];

    // Of the open endpoints, those that exist answer without a token, and every other endpoint gives 401.
    [Fact]
    public async Task Only_the_open_endpoints_answer_without_a_token()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var endpoints = Endpoints(api).ToList();
        var answered = new List<string>();

        foreach (var (method, pattern) in endpoints)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), Path(pattern));
            if (method is "POST" or "PUT" or "PATCH")
            {
                request.Content = new StringContent(ValidJson, Encoding.UTF8, "application/json");
            }

            var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
            {
                answered.Add($"{method} {pattern}");
            }
        }

        var existingOpen =
            OpenEndpoints.Intersect(endpoints.Select(endpoint => $"{endpoint.Method} {endpoint.Pattern}"));
        Assert.Equal(existingOpen.Order(), answered.Order());
    }

    // A path without an endpoint, also an id that the route's constraint does not accept, gets 401 from the fallback
    // policy and not 404, so that a caller without a token cannot tell which paths exist.
    [Theory]
    [InlineData("/api/finns-inte")]
    [InlineData("/api/problems/abc")]
    public async Task A_path_without_an_endpoint_gives_401_without_a_token(string path)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await api.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        await AssertUnauthorizedAsync(response);
    }

    [Theory]
    [Trait("Abuse", "MB-3.1")]
    [InlineData("POST")]
    [InlineData("GET")]
    public async Task A_problem_endpoint_without_a_token_gives_401_and_returns_or_saves_nothing(string method)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var target = await api.ProblemIdAsync("M/S Nordvind", ProblemStatus.Open);
        var before = await api.CountProblemsAsync();

        var response = await SendAsync(api.CreateClient(), method, target);

        await AssertUnauthorizedAsync(response);
        Assert.DoesNotContain(target.ToString(), await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken));
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    // Malin Lind is staff on M/S Nordvind. With the role changed to route manager, or the unit to M/S Sydvind, the
    // token would read M/S Sydvind's problem or log a problem there, if the API accepted it.
    [Theory]
    [Trait("Abuse", "MB-4.2")]
    [InlineData("POST", "role")]
    [InlineData("GET", "role")]
    [InlineData("POST", "unit_id")]
    [InlineData("GET", "unit_id")]
    public async Task A_token_with_a_claim_changed_without_the_key_gives_401(string method, string claim)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var sydvind = await api.ShipIdAsync("M/S Sydvind");
        var target = await api.ProblemIdAsync("M/S Sydvind", ProblemStatus.Open);
        var before = await api.CountProblemsAsync();
        UseToken(client, WithPayload(TokenOf(client), payload =>
        {
            if (claim == "role")
            {
                payload["role"] = Roles.RouteManager;
            }
            else
            {
                payload["unit_id"] = sydvind;
            }
        }));

        var response = await SendAsync(client, method, target);

        await AssertUnauthorizedAsync(response);
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    // Malin Lind's token, signed again with the API's key but with claims that TokenService never writes. The policies
    // read the user as the services do, so the token gets 403, or 404 when it may read but has no unit. Never a 500.
    [Theory]
    [InlineData("POST", "unit_id", "\"abc\"", HttpStatusCode.Forbidden)]
    [InlineData("GET", "unit_id", "\"abc\"", HttpStatusCode.NotFound)]
    [InlineData("POST", "unit_id", "-1", HttpStatusCode.Forbidden)]
    [InlineData("GET", "unit_id", "-1", HttpStatusCode.NotFound)]
    [InlineData("POST", "unit_id", "\"\"", HttpStatusCode.Forbidden)]
    [InlineData("GET", "unit_id", "\"\"", HttpStatusCode.NotFound)]
    [InlineData("POST", "unit_type", "[\"Ship\", \"Terminal\"]", HttpStatusCode.Forbidden)]
    [InlineData("GET", "unit_type", "[\"Ship\", \"Terminal\"]", HttpStatusCode.NotFound)]
    [InlineData("POST", "sub", null, HttpStatusCode.Forbidden)]
    [InlineData("GET", "sub", null, HttpStatusCode.Forbidden)]
    [InlineData("POST", "role", null, HttpStatusCode.Forbidden)]
    [InlineData("GET", "role", null, HttpStatusCode.Forbidden)]
    public async Task A_signed_token_with_claims_that_TokenService_never_writes_gives_403_or_404_and_never_500(
        string method, string claim, string? jsonValue, HttpStatusCode expected)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var target = await api.ProblemIdAsync("M/S Nordvind", ProblemStatus.Open);
        var before = await api.CountProblemsAsync();
        UseToken(client, SignedAgain(api, TokenOf(client), payload =>
        {
            payload.Remove(claim);
            if (jsonValue is not null)
            {
                payload[claim] = JsonNode.Parse(jsonValue);
            }
        }));

        var response = await SendAsync(client, method, target);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(target.ToString(), await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken));
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    // The token lives 15 minutes, and the validation allows 30 seconds of clock skew.
    [Theory]
    [InlineData("POST")]
    [InlineData("GET")]
    public async Task An_expired_token_gives_401(string method)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var target = await api.ProblemIdAsync("M/S Nordvind", ProblemStatus.Open);

        api.Time.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(31));
        var response = await SendAsync(client, method, target);

        await AssertUnauthorizedAsync(response);
    }

    // alg-none is Malin Lind's token without a signature, with "alg": "none" in the header.
    [Theory]
    [InlineData("POST", "abc.def.ghi")]
    [InlineData("GET", "abc.def.ghi")]
    [InlineData("POST", "abc")]
    [InlineData("GET", "abc")]
    [InlineData("POST", "alg-none")]
    [InlineData("GET", "alg-none")]
    public async Task A_token_that_is_not_a_valid_jwt_gives_401_and_never_500(string method, string token)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var target = await api.ProblemIdAsync("M/S Nordvind", ProblemStatus.Open);
        UseToken(client, token == "alg-none" ? WithoutSignature(TokenOf(client)) : token);

        var response = await SendAsync(client, method, target);

        await AssertUnauthorizedAsync(response);
    }

    // POST logs a valid problem and GET reads the problem with the id, so a valid token would get 201 or 200.
    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, Guid id) =>
        method == "POST"
            ? client.PostAsync(
                "/api/problems",
                new StringContent(ValidJson, Encoding.UTF8, "application/json"),
                TestContext.Current.CancellationToken)
            : client.GetAsync($"/api/problems/{id}", TestContext.Current.CancellationToken);

    private static async Task AssertUnauthorizedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("Exception", body);
    }

    private static IEnumerable<(string Method, string Pattern)> Endpoints(ApiFactory api) =>
        api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint =>
                (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => (method, "/" + endpoint.RoutePattern.RawText!.TrimStart('/'))));

    // A value for each route parameter that its constraint accepts, so that the request reaches the endpoint.
    private static string Path(string pattern) =>
        Regex.Replace(pattern, "{[^}]*}", parameter => parameter.Value.Contains(":int", StringComparison.Ordinal)
            ? "1"
            : Guid.NewGuid().ToString());

    private static string TokenOf(HttpClient client) => client.DefaultRequestHeaders.Authorization!.Parameter!;

    private static void UseToken(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    private static string WithPayload(string token, Action<JsonObject> change)
    {
        var parts = token.Split('.');
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!.AsObject();
        change(payload);
        return $"{parts[0]}.{Base64UrlEncoder.Encode(payload.ToJsonString())}.{parts[2]}";
    }

    // The token's payload with the change, signed with the API's own key as TokenService signs.
    private static string SignedAgain(ApiFactory api, string token, Action<JsonObject> change)
    {
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(token.Split('.')[1]))!.AsObject();
        change(payload);
        var key = api.Services.GetRequiredService<IOptions<JwtOptions>>().Value.CreateSigningKey();
        return new JsonWebTokenHandler().CreateToken(
            payload.ToJsonString(), new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
    }

    private static string WithoutSignature(string token)
    {
        var header = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""");
        return $"{header}.{token.Split('.')[1]}.";
    }
}
