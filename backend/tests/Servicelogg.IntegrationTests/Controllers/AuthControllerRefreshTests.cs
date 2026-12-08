using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Npgsql;
using Servicelogg.Api.Data;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// POST /api/auth/refresh and POST /api/auth/logout. Every call is sent without an access token, as when it has expired.
[Collection(DatabaseCollection.Name)]
public class AuthControllerRefreshTests(PostgresFixture postgres)
{
    private static readonly TimeSpan SevenDays = TimeSpan.FromDays(7);
    private static readonly TimeSpan HoldAtMost = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task A_refresh_gives_a_new_pair_and_the_old_refresh_token_stops_working()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var login = await LoginAsync(client);
        api.Time.Advance(TimeSpan.FromMinutes(20));

        var refreshed = await ReadTokensAsync(await RefreshAsync(client, login.RefreshToken));
        var again = await RefreshAsync(client, login.RefreshToken);

        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        var accessToken = new JsonWebToken(refreshed.AccessToken);
        Assert.Equal(new JsonWebToken(login.AccessToken).Subject, accessToken.Subject);
        Assert.Equal(Roles.Staff, accessToken.GetClaim("role").Value);
        Assert.Equal(api.Time.GetUtcNow().AddMinutes(15), refreshed.ExpiresAt);
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode);
    }

    [Fact]
    public async Task A_reused_refresh_token_gives_401_and_revokes_the_chain_so_that_the_latest_is_rejected_too()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var first = (await LoginAsync(client)).RefreshToken;
        var second = (await ReadTokensAsync(await RefreshAsync(client, first))).RefreshToken;
        var latest = (await ReadTokensAsync(await RefreshAsync(client, second))).RefreshToken;
        var otherLogin = (await LoginAsync(client)).RefreshToken;

        var reused = await RefreshAsync(client, first);
        var afterReuse = await RefreshAsync(client, latest);
        var other = await RefreshAsync(client, otherLogin);

        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Theory]
    [InlineData(7 * 24 * 60 * 60 - 1, HttpStatusCode.OK)]
    [InlineData(7 * 24 * 60 * 60, HttpStatusCode.Unauthorized)]
    public async Task A_refresh_token_is_rejected_when_7_days_have_passed_since_the_login(
        int secondsAfterLogin, HttpStatusCode expected)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var token = (await LoginAsync(client)).RefreshToken;

        api.Time.Advance(TimeSpan.FromSeconds(secondsAfterLogin));
        var response = await RefreshAsync(client, token);

        Assert.Equal(expected, response.StatusCode);
    }

    // Without the fixed end, each refresh would give 7 more days, and a stolen token could be renewed for ever.
    [Fact]
    public async Task A_chain_rotated_every_day_is_rejected_when_7_days_have_passed_since_the_login()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var loginTime = api.Time.GetUtcNow();
        var token = (await LoginAsync(client)).RefreshToken;

        for (var day = 1; day <= 6; day++)
        {
            api.Time.Advance(TimeSpan.FromDays(1));
            token = (await ReadTokensAsync(await RefreshAsync(client, token))).RefreshToken;
        }

        api.Time.Advance(TimeSpan.FromDays(1));
        var afterSevenDays = await RefreshAsync(client, token);

        Assert.Equal(HttpStatusCode.Unauthorized, afterSevenDays.StatusCode);
        var chain = await ChainAsync(api);
        Assert.Equal(7, chain.Count);
        Assert.All(chain, stored => Assert.Equal(loginTime + SevenDays, stored.ExpiresAt));
    }

    [Fact]
    public async Task After_logout_the_refresh_token_is_rejected()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var token = (await LoginAsync(client)).RefreshToken;

        var logout = await LogoutAsync(client, token);
        var refresh = await RefreshAsync(client, token);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    // Afterwards the token does not work either way, and the answer does not tell if it existed.
    [Fact]
    public async Task Logout_gives_204_also_for_an_unknown_or_already_revoked_token()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var token = (await LoginAsync(client)).RefreshToken;
        await LogoutAsync(client, token);

        var revoked = await LogoutAsync(client, token);
        var unknown = await LogoutAsync(client, UnknownToken());

        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, unknown.StatusCode);
        Assert.Empty(await unknown.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Only_the_SHA256_hash_of_each_refresh_token_is_stored()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var login = await LoginAsync(client);
        var refreshed = await ReadTokensAsync(await RefreshAsync(client, login.RefreshToken));

        var stored = (await ChainAsync(api)).Select(token => token.TokenHash);

        Assert.Equal(32, Base64Url.DecodeFromChars(login.RefreshToken).Length);
        Assert.Equal(
            new[] { Sha256Hex(login.RefreshToken), Sha256Hex(refreshed.RefreshToken) }.Order(),
            stored.Order());
    }

    [Fact]
    public async Task An_unknown_expired_reused_or_revoked_refresh_token_gives_the_same_401()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var reusedToken = (await LoginAsync(client)).RefreshToken;
        await ReadTokensAsync(await RefreshAsync(client, reusedToken));
        var revokedToken = (await LoginAsync(client)).RefreshToken;
        await LogoutAsync(client, revokedToken);
        var expiredToken = (await LoginAsync(client)).RefreshToken;

        var reused = await RefreshAsync(client, reusedToken);
        var revoked = await RefreshAsync(client, revokedToken);
        var unknown = await RefreshAsync(client, UnknownToken());
        api.Time.Advance(SevenDays);
        var expired = await RefreshAsync(client, expiredToken);

        HttpResponseMessage[] responses = [reused, revoked, unknown, expired];
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        var problems = await Task.WhenAll(responses.Select(Problems.WithoutTraceIdAsync));
        Assert.False(string.IsNullOrWhiteSpace(JsonNode.Parse(problems[0].Body)!["title"]?.GetValue<string>()));
        Assert.Single(problems.Distinct());
    }

    // Ten refreshes with the same token are held until each of them has read it, so that all have seen it unused
    // before any of them changes it. The chain's lock lets them change it one at a time: the first gets a new pair,
    // and the next finds the token used, as when a stolen token is used next to the real one, and revokes the chain.
    [Fact]
    public async Task Refreshes_sent_at_once_with_the_same_token_give_one_new_pair_and_then_revoke_the_chain()
    {
        const int refreshes = 10;
        var holdReads = 0;
        var reads = 0;
        var allHaveRead = new TaskCompletionSource();
        var interceptor = new PausingCommandInterceptor(async sql =>
        {
            if (Volatile.Read(ref holdReads) == 1 && ReadsATokenByItsHash(sql))
            {
                if (Interlocked.Increment(ref reads) == refreshes)
                {
                    allHaveRead.TrySetResult();
                }

                await allHaveRead.Task.WaitAsync(HoldAtMost);
            }
        });
        await using var api = WithInterceptor(interceptor, await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var token = (await LoginAsync(client)).RefreshToken;
        Volatile.Write(ref holdReads, 1);

        var responses = await Task.WhenAll(Enumerable.Range(0, refreshes).Select(_ => RefreshAsync(client, token)));

        var succeeded = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(
            responses.Where(response => response != succeeded),
            response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        var chain = await ChainAsync(api);
        Assert.Equal(2, chain.Count);
        Assert.All(chain, stored => Assert.NotNull(stored.RevokedAt));
        var successor = (await ReadTokensAsync(succeeded)).RefreshToken;
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, successor)).StatusCode);
    }

    // The latest token is held in its rotation, after it has been marked as used and before its successor is saved.
    // Meanwhile the chain is revoked, by a logout with the latest token or by a refresh with the used first token. The
    // revocation waits for the rotation and then revokes the successor too.
    [Theory]
    [InlineData("logout", HttpStatusCode.NoContent)]
    [InlineData("reuse", HttpStatusCode.Unauthorized)]
    public async Task A_revocation_sent_during_a_rotation_revokes_the_token_that_the_rotation_gives(
        string revocation, HttpStatusCode expected)
    {
        var rotation = new HeldCommand(MarksATokenAsUsed);
        var database = await postgres.CreateDatabaseAsync();
        await using var api = WithInterceptor(rotation.Interceptor, database);
        var client = api.CreateClient();
        var first = (await LoginAsync(client)).RefreshToken;
        var latest = (await ReadTokensAsync(await RefreshAsync(client, first))).RefreshToken;
        rotation.Arm();

        var rotating = RefreshAsync(client, latest);
        await rotation.IsHeld.WaitAsync(HoldAtMost, TestContext.Current.CancellationToken);
        var revoking = revocation == "logout" ? LogoutAsync(client, latest) : RefreshAsync(client, first);
        await WaitUntilACallWaitsForALockAsync(database);
        rotation.Release();

        var rotated = await ReadTokensAsync(await rotating);
        Assert.Equal(expected, (await revoking).StatusCode);
        var chain = await ChainAsync(api);
        Assert.Equal(3, chain.Count);
        Assert.All(chain, stored => Assert.NotNull(stored.RevokedAt));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, rotated.RefreshToken)).StatusCode);
    }

    // The client hangs up while its refresh is held after the token has been read. The rotation gets the cancellation
    // and stops before it changes anything, as if the call had never been sent, so the client can try again.
    [Fact]
    public async Task A_refresh_that_the_client_cancels_before_the_rotation_leaves_the_token_unused()
    {
        var read = new HeldCommand(ReadsATokenByItsHash);
        var aborted = new AbortedRequestSignal();
        await using var api = WithInterceptor(read.Interceptor, await postgres.CreateDatabaseAsync(), aborted);
        var client = api.CreateClient();
        var token = (await LoginAsync(client)).RefreshToken;
        read.Arm();

        await PostAndHangUpAsync(client, "/api/auth/refresh", token, read, aborted);

        Assert.Null(Assert.Single(await ChainAsync(api)).UsedAt);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(client, token)).StatusCode);
    }

    // The client hangs up while its refresh with a used token is held after the rotation has found the token used.
    // The server then knows that two have the chain, and the revocation goes on although the call is cancelled. A
    // client that hangs up before that changes nothing, and gets neither an answer nor a token.
    [Fact]
    public async Task A_reused_refresh_token_revokes_the_chain_also_when_the_client_hangs_up()
    {
        var rotation = new HeldCommand(MarksATokenAsUsed);
        var aborted = new AbortedRequestSignal();
        await using var api = WithInterceptor(rotation.Interceptor, await postgres.CreateDatabaseAsync(), aborted);
        var client = api.CreateClient();
        var first = (await LoginAsync(client)).RefreshToken;
        var latest = (await ReadTokensAsync(await RefreshAsync(client, first))).RefreshToken;
        rotation.Arm();

        await PostAndHangUpAsync(client, "/api/auth/refresh", first, rotation, aborted);

        var chain = await ChainAsync(api);
        Assert.Equal(2, chain.Count);
        Assert.All(chain, stored => Assert.NotNull(stored.RevokedAt));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, latest)).StatusCode);
    }

    // The client hangs up while its logout is held after the token has been read. The revocation does not get the
    // cancellation, so the chain is revoked although the client never gets its 204.
    [Fact]
    public async Task A_logout_revokes_the_chain_also_when_the_client_hangs_up()
    {
        var read = new HeldCommand(ReadsATokenByItsHash);
        var aborted = new AbortedRequestSignal();
        await using var api = WithInterceptor(read.Interceptor, await postgres.CreateDatabaseAsync(), aborted);
        var client = api.CreateClient();
        var first = (await LoginAsync(client)).RefreshToken;
        var latest = (await ReadTokensAsync(await RefreshAsync(client, first))).RefreshToken;
        read.Arm();

        await PostAndHangUpAsync(client, "/api/auth/logout", latest, read, aborted);

        var chain = await ChainAsync(api);
        Assert.Equal(2, chain.Count);
        Assert.All(chain, stored => Assert.NotNull(stored.RevokedAt));
    }

    [Theory]
    [InlineData("/api/auth/refresh", "{ }")]
    [InlineData("/api/auth/refresh", """{ "refreshToken": "   " }""")]
    [InlineData("/api/auth/logout", "{ }")]
    [InlineData("/api/auth/logout", """{ "refreshToken": "   " }""")]
    public async Task A_call_without_a_refresh_token_gives_400_with_the_field(string path, string json)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await PostJsonAsync(api.CreateClient(), path, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        var fields = problem!["errors"]!.AsObject().Select(error => error.Key);
        Assert.Contains("refreshToken", fields, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("/api/auth/refresh")]
    [InlineData("/api/auth/logout")]
    public async Task A_call_with_broken_json_gives_400_without_a_stack_trace(string path)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await PostJsonAsync(api.CreateClient(), path, """{ "refreshToken": "abc", """);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(" at ", body);
        Assert.DoesNotContain("Exception", body);
    }

    // The body of a 200 from login and refresh, with the names that the client reads.
    private sealed record Tokens(string AccessToken, DateTimeOffset ExpiresAt, string RefreshToken);

    private static async Task<Tokens> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = SeedAccounts.MalinLind, password = SeedAccounts.Password },
            TestContext.Current.CancellationToken);
        return await ReadTokensAsync(response);
    }

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken }, TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> LogoutAsync(HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/api/auth/logout", new { refreshToken }, TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string path, string json) =>
        client.PostAsync(
            path, new StringContent(json, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

    private static async Task<Tokens> ReadTokensAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Tokens>(TestContext.Current.CancellationToken))!;
    }

    private static Task<List<RefreshToken>> ChainAsync(ApiFactory api) =>
        api.QueryDatabaseAsync(db =>
            db.RefreshTokens.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));

    private static ApiFactory WithInterceptor(
        PausingCommandInterceptor interceptor, string database, AbortedRequestSignal? aborted = null) =>
        new(database)
        {
            TestServices = services =>
            {
                services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(interceptor));
                if (aborted is not null)
                {
                    services.AddSingleton<IStartupFilter>(aborted);
                }
            },
        };

    // Sends a refresh or logout, cancels it as a client that hangs up while the server is held, lets the server go on
    // and waits until it has finished the request.
    private static async Task PostAndHangUpAsync(
        HttpClient client, string path, string refreshToken, HeldCommand held, AbortedRequestSignal aborted)
    {
        using var hangUp = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var call = client.PostAsJsonAsync(path, new { refreshToken }, hangUp.Token);
        await held.IsHeld.WaitAsync(HoldAtMost, TestContext.Current.CancellationToken);
        await hangUp.CancelAsync();
        held.Release();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
        await aborted.Finished.WaitAsync(HoldAtMost, TestContext.Current.CancellationToken);
    }

    private static bool ReadsATokenByItsHash(string sql) =>
        sql.StartsWith("SELECT", StringComparison.Ordinal)
        && sql.Contains("FROM \"RefreshTokens\"", StringComparison.Ordinal)
        && sql.Contains("\"TokenHash\" =", StringComparison.Ordinal);

    private static bool MarksATokenAsUsed(string sql) =>
        sql.StartsWith("UPDATE \"RefreshTokens\"", StringComparison.Ordinal)
        && sql.Contains("SET \"UsedAt\" =", StringComparison.Ordinal);

    // Asks PostgreSQL until a connection to the test's database waits for a lock, a row's or an advisory lock.
    private static async Task WaitUntilACallWaitsForALockAsync(string database)
    {
        await using var dataSource = NpgsqlDataSource.Create(database);
        var deadline = DateTimeOffset.UtcNow + HoldAtMost;
        while (DateTimeOffset.UtcNow < deadline)
        {
            await using var command = dataSource.CreateCommand(
                "SELECT count(*) FROM pg_stat_activity " +
                "WHERE datname = current_database() AND wait_event_type = 'Lock'");
            if ((long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))! > 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken);
        }

        Assert.Fail("No call waited for a lock.");
    }

    private static string Sha256Hex(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string UnknownToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    // Holds a call after the first command that matches, once armed, until the test releases it.
    private sealed class HeldCommand
    {
        private readonly TaskCompletionSource held = new();
        private readonly TaskCompletionSource released = new();
        private int armed;

        public HeldCommand(Func<string, bool> matches) =>
            Interceptor = new PausingCommandInterceptor(async sql =>
            {
                if (matches(sql) && Interlocked.Exchange(ref armed, 0) == 1)
                {
                    held.SetResult();
                    await released.Task.WaitAsync(HoldAtMost);
                }
            });

        public PausingCommandInterceptor Interceptor { get; }

        public Task IsHeld => held.Task;

        public void Arm() => Volatile.Write(ref armed, 1);

        public void Release() => released.SetResult();
    }
}
