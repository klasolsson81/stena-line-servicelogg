using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

[Collection(DatabaseCollection.Name)]
public class AuthControllerTests(PostgresFixture postgres)
{
    private const string UnknownEmail = "ingen.alls@servicelogg.test";
    private const string WrongPassword = "Fel-losenord-123";

    // One account for each column in the authorization matrix: the role and where the user works.
    [Theory]
    [InlineData(SeedAccounts.MalinLind, Roles.Staff, "Ship", "M/S Nordvind")]
    [InlineData(SeedAccounts.PatrikHolm, Roles.Staff, "Terminal", "Terminal Göteborg")]
    [InlineData(SeedAccounts.HenrikBerg, Roles.ShiftLeader, "Ship", "M/S Nordvind")]
    [InlineData(SeedAccounts.KarinSjo, Roles.ShiftLeader, "Terminal", "Terminal Göteborg")]
    [InlineData(SeedAccounts.EvaNyman, Roles.RouteManager, null, null)]
    public async Task A_seeded_account_logs_in_and_gets_its_role_and_unit_in_the_token(
        string email, string role, string? unitType, string? unitName)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await LoginAsync(api.CreateClient(), email, SeedAccounts.Password);

        var body = await ReadBodyAsync(response);
        Assert.Equal(["accessToken", "expiresAt"], body.Select(property => property.Key).Order());
        var token = new JsonWebToken(body["accessToken"]!.GetValue<string>());
        var userId = await api.QueryDatabaseAsync(db =>
            db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync(TestContext.Current.CancellationToken));
        Assert.Equal(userId, token.Subject);
        Assert.Equal(role, token.GetClaim("role").Value);
        Assert.Equal(unitType, ValueOrNull(token, "unit_type"));
        Assert.Equal(await UnitIdAsync(api, unitType, unitName), ValueOrNull(token, "unit_id"));
    }

    [Fact]
    public async Task The_token_has_no_email_no_name_and_no_other_claims()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var token = await LoginAndReadTokenAsync(api.CreateClient(), SeedAccounts.MalinLind);

        Assert.Equal(
            ["aud", "exp", "iat", "iss", "nbf", "role", "sub", "unit_id", "unit_type"],
            token.Claims.Select(claim => claim.Type).Order());
        var payload = Base64UrlEncoder.Decode(token.EncodedPayload);
        Assert.DoesNotContain(SeedAccounts.MalinLind, payload, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Malin Lind", payload, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExpiresAt_and_exp_are_15_minutes_after_the_login()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        api.Time.Advance(TimeSpan.FromMinutes(42));
        var loginTime = api.Time.GetUtcNow();

        var response = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);

        var body = await ReadBodyAsync(response);
        var token = new JsonWebToken(body["accessToken"]!.GetValue<string>());
        Assert.Equal(loginTime.AddMinutes(15), body["expiresAt"]!.GetValue<DateTimeOffset>());
        Assert.Equal(loginTime.AddMinutes(15).UtcDateTime, token.ValidTo);
        Assert.Equal(loginTime.UtcDateTime, token.IssuedAt);
        Assert.Equal(loginTime.UtcDateTime, token.ValidFrom);
    }

    [Fact]
    public async Task A_wrong_email_and_a_wrong_password_give_the_same_401()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();

        var wrongEmail = await LoginAsync(client, UnknownEmail, SeedAccounts.Password);
        var wrongPassword = await LoginAsync(client, SeedAccounts.MalinLind, WrongPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongEmail.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        var problem = await ProblemWithoutTraceIdAsync(wrongEmail);
        Assert.False(string.IsNullOrWhiteSpace(JsonNode.Parse(problem.Body)!["title"]?.GetValue<string>()));
        Assert.Equal(problem, await ProblemWithoutTraceIdAsync(wrongPassword));
    }

    // A hash in the wrong format is rejected at once. The made-up hash must make the hasher do the same work as the
    // hash of a real account, so it has the same format version, algorithm, iteration count and salt length.
    [Fact]
    public async Task An_unknown_email_checks_the_password_once_against_a_hash_like_a_real_one()
    {
        var hasher = new CountingPasswordHasher();
        await using var api = WithHasher(hasher, await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();

        await AssertOne401WithOneCheckAsync(client, hasher, UnknownEmail, SeedAccounts.Password);

        var realHash = await api.QueryDatabaseAsync(db =>
            db.Users.Select(u => u.PasswordHash!).FirstAsync(TestContext.Current.CancellationToken));
        Assert.Equal(HashHeader(realHash), HashHeader(hasher.LastVerifiedHash!));
    }

    [Fact]
    public async Task A_wrong_password_checks_the_password_once()
    {
        var hasher = new CountingPasswordHasher();
        await using var api = WithHasher(hasher, await postgres.CreateDatabaseAsync());

        await AssertOne401WithOneCheckAsync(api.CreateClient(), hasher, SeedAccounts.MalinLind, WrongPassword);
    }

    [Fact]
    public async Task A_locked_account_checks_the_password_once()
    {
        var hasher = new CountingPasswordHasher();
        await using var api = WithHasher(hasher, await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await FailAsync(client, SeedAccounts.MalinLind, times: 5);

        await AssertOne401WithOneCheckAsync(client, hasher, SeedAccounts.MalinLind, SeedAccounts.Password);
        await AssertOne401WithOneCheckAsync(client, hasher, SeedAccounts.MalinLind, WrongPassword);
    }

    [Fact]
    public async Task After_five_failed_attempts_even_the_right_password_gives_the_same_401()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var wrongEmail = await ProblemWithoutTraceIdAsync(await LoginAsync(client, UnknownEmail, WrongPassword));

        await FailAsync(client, SeedAccounts.MalinLind, times: 5);
        var response = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(wrongEmail, await ProblemWithoutTraceIdAsync(response));
    }

    // The fifth failure in a row locks the account, not an earlier one, and a login with the right password starts the
    // count over.
    [Fact]
    public async Task Four_failed_attempts_do_not_lock_and_a_login_starts_the_count_over()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();

        await FailAsync(client, SeedAccounts.MalinLind, times: 4);
        var afterFour = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);
        await FailAsync(client, SeedAccounts.MalinLind, times: 4);
        var afterFourMore = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);

        Assert.Equal(HttpStatusCode.OK, afterFour.StatusCode);
        Assert.Equal(HttpStatusCode.OK, afterFourMore.StatusCode);
    }

    // After four failures, a fifth is held in the password check while the right password is sent. The logins for an
    // e-mail run one at a time, so the right password is not tried before the fifth failure has locked the account.
    // The fifth failure writes the e-mail in capitals, which is the same account and so the same lock.
    [Fact]
    public async Task The_right_password_sent_while_a_fifth_failure_is_checked_gets_no_token_and_the_account_locks()
    {
        var holdFailures = false;
        var fifthFailureIsChecked = new TaskCompletionSource();
        using var releaseFifthFailure = new ManualResetEventSlim();
        var hasher = new PausingPasswordHasher((_, password) =>
        {
            if (holdFailures && password == WrongPassword)
            {
                fifthFailureIsChecked.TrySetResult();
                releaseFifthFailure.Wait(TimeSpan.FromSeconds(30));
            }
        });
        await using var api = WithHasher(hasher, await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await FailAsync(client, SeedAccounts.MalinLind, times: 4);
        holdFailures = true;

        var fifthFailure = LoginAsync(client, SeedAccounts.MalinLind.ToUpperInvariant(), WrongPassword);
        await fifthFailureIsChecked.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        var rightPassword = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);
        releaseFifthFailure.Set();

        Assert.Equal(HttpStatusCode.Unauthorized, rightPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await fifthFailure).StatusCode);
        var user = await ReadUserAsync(api, SeedAccounts.MalinLind);
        Assert.Equal(api.Time.GetUtcNow().AddMinutes(5), user.LockoutEnd);
    }

    // After four failures, the right password is held in the password check while a failure is sent. The failure is
    // rejected without being tried or counted, so the right password still gets its token. Like every 401, the
    // rejected failure checks the password once, against the made-up hash.
    [Fact]
    public async Task A_login_sent_while_another_is_checked_is_rejected_and_not_counted()
    {
        var rightPasswordIsChecked = new TaskCompletionSource();
        using var releaseRightPassword = new ManualResetEventSlim();
        var hashesCheckedMeanwhile = new ConcurrentQueue<string>();
        var hasher = new PausingPasswordHasher((hash, password) =>
        {
            if (password == SeedAccounts.Password)
            {
                rightPasswordIsChecked.TrySetResult();
                releaseRightPassword.Wait(TimeSpan.FromSeconds(30));
            }
            else if (rightPasswordIsChecked.Task.IsCompleted)
            {
                hashesCheckedMeanwhile.Enqueue(hash);
            }
        });
        await using var api = WithHasher(hasher, await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await FailAsync(client, SeedAccounts.MalinLind, times: 4);

        var rightPassword = LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);
        await rightPasswordIsChecked.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        var rejected = await LoginAsync(client, SeedAccounts.MalinLind, WrongPassword);
        releaseRightPassword.Set();

        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await rightPassword).StatusCode);
        var user = await ReadUserAsync(api, SeedAccounts.MalinLind);
        Assert.Equal(0, user.AccessFailedCount);
        Assert.Null(user.LockoutEnd);
        Assert.NotEqual(user.PasswordHash, Assert.Single(hashesCheckedMeanwhile));
    }

    // Ten failures arrive at the same time, five times over. All ten wait in the password check until the others have
    // come that far, so one of them holds the lock while the other nine are rejected.
    [Fact]
    public async Task A_burst_of_failures_tries_one_password_at_a_time_and_the_fifth_tried_locks_the_account()
    {
        const int attempts = 10;
        var accountHash = "";
        var triedPasswords = 0;
        using var allAreChecked = new Barrier(attempts);
        var hasher = new PausingPasswordHasher((hash, password) =>
        {
            if (hash == accountHash)
            {
                Interlocked.Increment(ref triedPasswords);
            }

            if (password == WrongPassword)
            {
                allAreChecked.SignalAndWait(TimeSpan.FromSeconds(30));
            }
        });
        await using var api = WithHasher(hasher, await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        accountHash = (await ReadUserAsync(api, SeedAccounts.MalinLind)).PasswordHash!;

        for (var burst = 1; burst <= 4; burst++)
        {
            await FailAtOnceAsync(client, SeedAccounts.MalinLind, attempts);
        }

        var afterFourBursts = await ReadUserAsync(api, SeedAccounts.MalinLind);
        await FailAtOnceAsync(client, SeedAccounts.MalinLind, attempts);
        var afterFiveBursts = await ReadUserAsync(api, SeedAccounts.MalinLind);
        var triedInFiveBursts = Volatile.Read(ref triedPasswords);
        var rightPassword = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);

        Assert.Equal(4, afterFourBursts.AccessFailedCount);
        Assert.Null(afterFourBursts.LockoutEnd);
        Assert.Equal(5, triedInFiveBursts);
        Assert.Equal(api.Time.GetUtcNow().AddMinutes(5), afterFiveBursts.LockoutEnd);
        Assert.Equal(HttpStatusCode.Unauthorized, rightPassword.StatusCode);
    }

    // Identity reads the real clock for the lockout unless the app gives it TimeProvider.
    [Fact]
    public async Task The_lockout_ends_after_five_minutes_on_the_apps_clock()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        await FailAsync(client, SeedAccounts.MalinLind, times: 5);

        api.Time.Advance(new TimeSpan(0, 4, 59));
        var stillLocked = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);
        api.Time.Advance(TimeSpan.FromSeconds(2));
        var unlocked = await LoginAsync(client, SeedAccounts.MalinLind, SeedAccounts.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, stillLocked.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
    }

    [Theory]
    [InlineData("""{ "password": "Servicelogg-Demo-2026" }""", "email")]
    [InlineData("""{ "email": "   ", "password": "Servicelogg-Demo-2026" }""", "email")]
    [InlineData("""{ "email": "malin.lind@servicelogg.test" }""", "password")]
    public async Task A_login_without_email_or_password_gives_400_with_the_field(string json, string field)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await PostJsonAsync(api.CreateClient(), json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        var fields = problem!["errors"]!.AsObject().Select(error => error.Key);
        Assert.Contains(field, fields, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_login_with_broken_json_gives_400_without_a_stack_trace()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await PostJsonAsync(api.CreateClient(), """{ "email": "malin.lind@servicelogg.test", """);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(" at ", body);
        Assert.DoesNotContain("Exception", body);
    }

    private static Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string json) =>
        client.PostAsync(
            "/api/auth/login",
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password }, TestContext.Current.CancellationToken);

    private static async Task<JsonWebToken> LoginAndReadTokenAsync(HttpClient client, string email)
    {
        var body = await ReadBodyAsync(await LoginAsync(client, email, SeedAccounts.Password));
        return new JsonWebToken(body["accessToken"]!.GetValue<string>());
    }

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;
    }

    // The trace id differs between two calls. Everything else in the ProblemDetails must be the same.
    private static async Task<(string? ContentType, string Body)> ProblemWithoutTraceIdAsync(
        HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        problem!.Remove("traceId");
        return (response.Content.Headers.ContentType?.ToString(), problem.ToJsonString());
    }

    private static async Task FailAsync(HttpClient client, string email, int times)
    {
        for (var attempt = 1; attempt <= times; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, WrongPassword)).StatusCode);
        }
    }

    private static async Task FailAtOnceAsync(HttpClient client, string email, int attempts)
    {
        var failures = await Task.WhenAll(Enumerable.Range(0, attempts)
            .Select(_ => LoginAsync(client, email, WrongPassword)));
        Assert.All(failures, failure => Assert.Equal(HttpStatusCode.Unauthorized, failure.StatusCode));
    }

    private static Task<AppUser> ReadUserAsync(ApiFactory api, string email) =>
        api.QueryDatabaseAsync(db =>
            db.Users.SingleAsync(u => u.Email == email, TestContext.Current.CancellationToken));

    private static async Task AssertOne401WithOneCheckAsync(
        HttpClient client, CountingPasswordHasher hasher, string email, string password)
    {
        var before = hasher.VerifyCalls;

        var response = await LoginAsync(client, email, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before + 1, hasher.VerifyCalls);
    }

    private static ApiFactory WithHasher(IPasswordHasher<AppUser> hasher, string database) => new(database)
    {
        TestServices = services => services.Replace(ServiceDescriptor.Singleton<IPasswordHasher<AppUser>>(hasher)),
    };

    // Identity's hash format v3: a format byte, the algorithm, the iteration count and the salt length, then the salt.
    private static (byte Format, uint Algorithm, uint Iterations, uint SaltLength) HashHeader(string hash)
    {
        var bytes = Convert.FromBase64String(hash);
        return (bytes[0],
            BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(1)),
            BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(5)),
            BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(9)));
    }

    private static string? ValueOrNull(JsonWebToken token, string claimType) =>
        token.TryGetClaim(claimType, out var claim) ? claim.Value : null;

    private static Task<string?> UnitIdAsync(ApiFactory api, string? unitType, string? unitName) => unitType switch
    {
        "Ship" => api.QueryDatabaseAsync(db => db.Ships
            .Where(s => s.Name == unitName)
            .Select(s => (string?)s.Id.ToString())
            .SingleAsync(TestContext.Current.CancellationToken)),
        "Terminal" => api.QueryDatabaseAsync(db => db.Terminals
            .Where(t => t.Name == unitName)
            .Select(t => (string?)t.Id.ToString())
            .SingleAsync(TestContext.Current.CancellationToken)),
        _ => Task.FromResult<string?>(null),
    };
}
