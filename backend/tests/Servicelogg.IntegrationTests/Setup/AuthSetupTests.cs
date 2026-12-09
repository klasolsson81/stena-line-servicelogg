using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;

namespace Servicelogg.IntegrationTests.Setup;

[Collection(DatabaseCollection.Name)]
public class AuthSetupTests(PostgresFixture postgres)
{
    // The start stops before the migration, so that a deploy without Jwt__Key leaves the database as it was.
    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public async Task The_api_stops_before_the_database_without_a_signing_key_of_at_least_32_bytes(int keyBytes)
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var api = new ApiFactory(database)
        {
            Settings = { ["Jwt:Key"] = new string('k', keyBytes) },
        };

        var exception = Assert.Throws<OptionsValidationException>(api.StartServer);
        Assert.Contains("Jwt:Key", exception.Message);
        Assert.Equal(0, await CountTablesAsync(database));
    }

    [Fact]
    public async Task The_api_starts_with_a_signing_key_of_32_bytes()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            Settings = { ["Jwt:Key"] = new string('k', 32) },
        };

        var response = await api.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_api_stops_before_the_database_without_a_refresh_token_lifetime_above_zero()
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var api = new ApiFactory(database)
        {
            Settings = { ["RefreshToken:Lifetime"] = "00:00:00" },
        };

        var exception = Assert.Throws<OptionsValidationException>(api.StartServer);
        Assert.Contains("RefreshToken:Lifetime", exception.Message);
        Assert.Equal(0, await CountTablesAsync(database));
    }

    [Fact]
    public async Task Identity_rejects_a_password_shorter_than_12_characters()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var elevenCharacters = await users.CreateAsync(NewUser("elva@servicelogg.test"), "Kort-losen1");
        var twelveCharacters = await users.CreateAsync(NewUser("tolv@servicelogg.test"), "Kort-losen12");

        Assert.Equal(["PasswordTooShort"], elevenCharacters.Errors.Select(error => error.Code));
        Assert.True(twelveCharacters.Succeeded);
    }

    [Fact]
    public async Task Identity_rejects_an_email_that_already_exists()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var result = await users.CreateAsync(
            NewUser(SeedAccounts.MalinLind.ToUpperInvariant(), userName: "malin.lind.2"), SeedAccounts.Password);

        Assert.Equal(["DuplicateEmail"], result.Errors.Select(error => error.Code));
    }

    [Fact]
    public async Task A_token_from_the_login_gives_the_role_and_keeps_the_claim_names()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var token = await AccessTokenAsync(api, SeedAccounts.HenrikBerg);

        var result = await AuthenticateAsync(api, token);

        Assert.True(result.Succeeded, result.Failure?.Message);
        Assert.True(result.Principal.IsInRole(Roles.ShiftLeader));
        Assert.NotNull(result.Principal.FindFirst("sub"));
        Assert.Equal("Ship", result.Principal.FindFirst("unit_type")?.Value);
    }

    // The token lives 15 minutes, and the validation allows 30 seconds of clock skew.
    [Theory]
    [InlineData(15 * 60 + 30, true)]
    [InlineData(15 * 60 + 31, false)]
    public async Task A_token_is_accepted_until_30_seconds_after_it_expires_on_the_apps_clock(
        int secondsAfterLogin, bool accepted)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var token = await AccessTokenAsync(api, SeedAccounts.MalinLind);

        api.Time.Advance(TimeSpan.FromSeconds(secondsAfterLogin));
        var result = await AuthenticateAsync(api, token);

        Assert.Equal(accepted, result.Succeeded);
    }

    [Fact]
    public async Task A_token_with_the_role_changed_without_the_key_is_rejected()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var parts = (await AccessTokenAsync(api, SeedAccounts.MalinLind)).Split('.');
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!;
        payload["role"] = Roles.RouteManager;
        var forged = $"{parts[0]}.{Base64UrlEncoder.Encode(payload.ToJsonString())}.{parts[2]}";

        var result = await AuthenticateAsync(api, forged);

        Assert.False(result.Succeeded);
        Assert.IsAssignableFrom<SecurityTokenInvalidSignatureException>(result.Failure);
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("en-annan-utfardare", null, false)]
    [InlineData(null, "en-annan-mottagare", false)]
    public async Task A_token_signed_with_the_key_is_accepted_only_from_the_issuer_to_the_audience(
        string? issuer, string? audience, bool accepted)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var now = api.Time.GetUtcNow().UtcDateTime;
        var token = SignedToken(api, now, now.AddMinutes(15), issuer, audience);

        var result = await AuthenticateAsync(api, token);

        Assert.Equal(accepted, result.Succeeded);
    }

    // Both times are within the clock skew, but a token that becomes valid only after it has expired is never valid.
    [Fact]
    public async Task A_token_with_nbf_after_exp_is_rejected()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var now = api.Time.GetUtcNow().UtcDateTime;
        var token = SignedToken(api, notBefore: now.AddSeconds(10), expires: now.AddSeconds(-10));

        var result = await AuthenticateAsync(api, token);

        Assert.False(result.Succeeded);
    }

    // A refresh token is 32 random bytes and not a JWT, so JwtBearer rejects it, and an endpoint that requires a login
    // answers as if there were no token. With her access token, Malin Lind would get the problem (#44).
    [Fact]
    public async Task A_refresh_token_sent_as_a_bearer_token_gives_401_and_reads_nothing()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = SeedAccounts.MalinLind, password = SeedAccounts.Password },
            TestContext.Current.CancellationToken);
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        var target = await api.ProblemIdAsync("M/S Nordvind", ProblemStatus.Open);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body!["refreshToken"]!.GetValue<string>());

        var response = await client.GetAsync($"/api/problems/{target}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(target.ToString(), await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken));
    }

    // Reads the database directly, because the API that would read it did not start.
    private static async Task<long> CountTablesAsync(string database)
    {
        await using var dataSource = NpgsqlDataSource.Create(database);
        await using var command = dataSource.CreateCommand(
            "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'");
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    // A token signed with the API's own key, so that only its issuer, audience and times decide if it is accepted.
    private static string SignedToken(
        ApiFactory api, DateTime notBefore, DateTime expires, string? issuer = null, string? audience = null)
    {
        var jwt = api.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer ?? jwt.Issuer,
            Audience = audience ?? jwt.Audience,
            Claims = new Dictionary<string, object> { ["sub"] = "ingen", ["role"] = Roles.RouteManager },
            IssuedAt = notBefore,
            NotBefore = notBefore,
            Expires = expires,
            SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });
    }

    private static AppUser NewUser(string email, string? userName = null) =>
        new() { Email = email, UserName = userName ?? email, DisplayName = "Ny Användare" };

    private static async Task<string> AccessTokenAsync(ApiFactory api, string email) =>
        (await api.LoggedInAs(email)).DefaultRequestHeaders.Authorization!.Parameter!;

    // Runs the API's JwtBearer handler on a request with the token, as UseAuthentication does. The tests of the
    // validation itself call it directly, so that they see that the token is rejected and not only a 401 from the
    // pipeline.
    private static async Task<AuthenticateResult> AuthenticateAsync(ApiFactory api, string token)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Headers.Authorization = $"Bearer {token}";
        return await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
    }
}
