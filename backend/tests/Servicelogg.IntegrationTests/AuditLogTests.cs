using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Servicelogg.Api.Data.Seed;

namespace Servicelogg.IntegrationTests;

// The log shows who did what to which problem, and when, where the database does not (#17, MB-8, the threat model's
// G-1 Repudiation). A line has ids and the time, never a password, a token, a name, an e-mail or the problem's text.
[Collection(DatabaseCollection.Name)]
public class AuditLogTests(PostgresFixture postgres)
{
    private const string Description = "Trasig läslampa i hytten";

    private const string Nordvind = "M/S Nordvind";

    private const string MessageText = "Restaurangen öppnar klockan 18";

    private const string MessageJson = $$"""{ "text": "{{MessageText}}" }""";

    private const string Assignee = "Elektriker Johan Ek";

    private const string AssignJson = $$"""{ "assigneeName": "{{Assignee}}" }""";

    private const string CreateJson =
        $$"""{ "category": "Cabin", "location": "Hytt 412", "severity": "Medium", "description": "{{Description}}" }""";

    [Fact]
    [Trait("Abuse", "MB-8.1")]
    public async Task An_attempt_to_reach_another_units_problem_is_logged_with_who_what_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = services => services.AddFakeLogging(),
        };
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        var anders = await api.LoggedInAs(SeedAccounts.AndersVik);
        var lena = await api.LoggedInAs(SeedAccounts.LenaStrand);
        var ct = TestContext.Current.CancellationToken;

        HttpStatusCode[] statuses =
        [
            (await anders.GetAsync($"/api/problems/{id}", ct)).StatusCode,
            (await anders.PutAsync($"/api/problems/{id}", Json(CreateJson), ct)).StatusCode,
            (await lena.PostAsync(
                $"/api/problems/{id}/close", Json("""{ "status": "Fixed", "closingNote": "Klar" }"""), ct)).StatusCode,
        ];

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.NotFound, status));
        var lines = LinesAbout(api, id);
        Assert.Equal(3, lines.Count);
        Assert.All(lines, line => Assert.Equal(LogLevel.Warning, line.Level));
        var now = api.Time.GetUtcNow().ToString("O");
        AssertLine(lines[0], await UserIdAsync(api, SeedAccounts.AndersVik), "read", now);
        AssertLine(lines[1], await UserIdAsync(api, SeedAccounts.AndersVik), "correct", now);
        AssertLine(lines[2], await UserIdAsync(api, SeedAccounts.LenaStrand), "close", now);
        AssertNothingSecret(lines);
    }

    [Fact]
    [Trait("Abuse", "MB-8.2")]
    public async Task A_corrected_problem_is_logged_with_who_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = services => services.AddFakeLogging(),
        };
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);

        var response = await malin.PutAsync($"/api/problems/{id}", Json(CreateJson), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var line = Assert.Single(LinesAbout(api, id));
        Assert.Equal(LogLevel.Information, line.Level);
        AssertLine(line, await UserIdAsync(api, SeedAccounts.MalinLind), "corrected", api.Time.GetUtcNow().ToString("O"));
        AssertNothingSecret([line]);
    }

    // PUT /api/problems/{id}/assignee came with #148, after the first run in production (#17).
    [Fact]
    [Trait("Abuse", "MB-8.1")]
    public async Task An_attempt_to_assign_another_units_problem_is_logged_with_who_what_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = services => services.AddFakeLogging(),
        };
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        var lena = await api.LoggedInAs(SeedAccounts.LenaStrand);

        var response = await lena.PutAsync(
            $"/api/problems/{id}/assignee", Json(AssignJson), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var line = Assert.Single(LinesAbout(api, id));
        Assert.Equal(LogLevel.Warning, line.Level);
        AssertLine(line, await UserIdAsync(api, SeedAccounts.LenaStrand), "assign", api.Time.GetUtcNow().ToString("O"));
        AssertNothingSecret([line]);
    }

    // The database keeps who is responsible, but not who assigned them.
    [Fact]
    [Trait("Abuse", "MB-8.2")]
    public async Task An_assigned_problem_is_logged_with_who_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = services => services.AddFakeLogging(),
        };
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await henrik.PutAsync(
            $"/api/problems/{id}/assignee", Json(AssignJson), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var line = Assert.Single(LinesAbout(api, id));
        Assert.Equal(LogLevel.Information, line.Level);
        AssertLine(line, await UserIdAsync(api, SeedAccounts.HenrikBerg), "assigned", api.Time.GetUtcNow().ToString("O"));
        AssertNothingSecret([line]);
    }

    // The database keeps who published a message and who changed or hid it last, but not every change (#17).
    [Fact]
    [Trait("Abuse", "MB-8.2")]
    public async Task A_published_changed_and_hidden_message_is_logged_with_who_what_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = services => services.AddFakeLogging(),
        };
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var ct = TestContext.Current.CancellationToken;

        var created = await henrik.PostAsync($"/api/departures/{departureId}/messages", Json(MessageJson), ct);
        var messageId = await IdAsync(created);
        var path = $"/api/departures/{departureId}/messages/{messageId}";
        var changed = await henrik.PutAsync(path, Json(MessageJson), ct);
        var hidden = await henrik.PostAsync($"{path}/hide", null, ct);

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.OK, HttpStatusCode.NoContent],
            [created.StatusCode, changed.StatusCode, hidden.StatusCode]);
        var lines = LinesAbout(api, messageId.ToString());
        Assert.Equal(3, lines.Count);
        Assert.All(lines, line => Assert.Equal(LogLevel.Information, line.Level));
        Assert.All(lines, line => Assert.Contains($"departure {departureId}", line.Message, StringComparison.Ordinal));
        var henrikId = await UserIdAsync(api, SeedAccounts.HenrikBerg);
        var now = api.Time.GetUtcNow().ToString("O");
        AssertLine(lines[0], henrikId, "published", now);
        AssertLine(lines[1], henrikId, "changed", now);
        AssertLine(lines[2], henrikId, "hid", now);
        AssertNothingSecret(lines);
    }

    [Fact]
    [Trait("Abuse", "MB-8.1")]
    public async Task An_attempt_to_reach_another_ships_messages_is_logged_with_who_what_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = services => services.AddFakeLogging(),
        };
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var lena = await api.LoggedInAs(SeedAccounts.LenaStrand);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var ct = TestContext.Current.CancellationToken;
        var messageId = await IdAsync(
            await henrik.PostAsync($"/api/departures/{departureId}/messages", Json(MessageJson), ct));
        var path = $"/api/departures/{departureId}/messages/{messageId}";

        HttpStatusCode[] statuses =
        [
            (await lena.PostAsync($"/api/departures/{departureId}/messages", Json(MessageJson), ct)).StatusCode,
            (await lena.PutAsync(path, Json(MessageJson), ct)).StatusCode,
            (await lena.PostAsync($"{path}/hide", null, ct)).StatusCode,
        ];

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.NotFound, status));
        var lenaId = await UserIdAsync(api, SeedAccounts.LenaStrand);
        var lines = LinesAbout(api, $"departure {departureId}")
            .Where(line => line.Message.Contains(lenaId, StringComparison.Ordinal))
            .ToList();
        Assert.Equal(3, lines.Count);
        Assert.All(lines, line => Assert.Equal(LogLevel.Warning, line.Level));
        var now = api.Time.GetUtcNow().ToString("O");
        AssertLine(lines[0], lenaId, "publish", now);
        AssertLine(lines[1], lenaId, "change", now);
        AssertLine(lines[2], lenaId, "hide", now);
        Assert.Contains(messageId.ToString(), lines[1].Message, StringComparison.Ordinal);
        Assert.Contains(messageId.ToString(), lines[2].Message, StringComparison.Ordinal);
        AssertNothingSecret(lines);
    }

    private static List<FakeLogRecord> LinesAbout(ApiFactory api, Guid problemId) =>
        LinesAbout(api, problemId.ToString());

    private static List<FakeLogRecord> LinesAbout(ApiFactory api, string text) =>
        api.Services.GetFakeLogCollector().GetSnapshot()
            .Where(record => record.Message.Contains(text, StringComparison.Ordinal))
            .ToList();

    private static async Task<Guid> IdAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        return body!["id"]!.GetValue<Guid>();
    }

    private static void AssertLine(FakeLogRecord line, string userId, string action, string time)
    {
        Assert.Contains(userId, line.Message, StringComparison.Ordinal);
        Assert.Contains(action, line.Message, StringComparison.Ordinal);
        Assert.Contains(time, line.Message, StringComparison.Ordinal);
    }

    private static void AssertNothingSecret(IEnumerable<FakeLogRecord> lines)
    {
        string[] secrets =
        [
            SeedAccounts.Password, "Bearer", "eyJ", "@servicelogg.test", "Anders Vik", "Lena Strand", "Malin Lind",
            "Henrik Berg", Description, Assignee, MessageText,
        ];
        Assert.All(lines, line => Assert.DoesNotContain(
            secrets, secret => line.Message.Contains(secret, StringComparison.OrdinalIgnoreCase)));
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private static async Task<Guid> CreateAsync(HttpClient client)
    {
        var response = await client.PostAsync("/api/problems", Json(CreateJson), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        return problem!["id"]!.GetValue<Guid>();
    }

    private static Task<string> UserIdAsync(ApiFactory api, string email) =>
        api.QueryDatabaseAsync(db => db.Users
            .Where(u => u.Email == email)
            .Select(u => u.Id)
            .SingleAsync(TestContext.Current.CancellationToken));
}
