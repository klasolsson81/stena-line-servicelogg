using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// PUT /api/problems/{id} (US-1.3): staff correct their own open problem during the shift, shift leaders change every
// open problem on their unit.
[Collection(DatabaseCollection.Name)]
public class ProblemsControllerUpdateTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";
    private const string Gothenburg = "Terminal Göteborg";

    private const string OnlyTheShiftLeader = "Bara skiftledaren får ändra problemet nu.";

    private const string CreateJson =
        """{ "category": "Cabin", "location": "Hytt 412", "severity": "Medium", "description": "Trasig läslampa" }""";

    private const string UpdateJson =
        """
        { "category": "TechnologyAndWifi", "location": "Hytt 414", "severity": "High",
          "description": "Ingen ström i hytten" }
        """;

    private static readonly (ProblemCategory, string, ProblemSeverity, string) Updated =
        (ProblemCategory.TechnologyAndWifi, "Hytt 414", ProblemSeverity.High, "Ingen ström i hytten");

    private static readonly (ProblemCategory, string, ProblemSeverity, string) AsCreated =
        (ProblemCategory.Cabin, "Hytt 412", ProblemSeverity.Medium, "Trasig läslampa");

    [Fact]
    [Trait("Krav", "AK-1.3.1")]
    public async Task The_creator_corrects_the_problem_while_its_departure_is_current()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);
        var before = await FindAsync(api, id);

        var response = await PutAsync(malin, id, UpdateJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(
            (id, "TechnologyAndWifi", "Hytt 414", "High", "Ingen ström i hytten", "Open", true),
            (body["id"]!.GetValue<Guid>(), Text(body, "category"), Text(body, "location"), Text(body, "severity"),
                Text(body, "description"), Text(body, "status"), body["canEdit"]?.GetValue<bool>()));
        var after = await FindAsync(api, id);
        Assert.Equal(Updated, Fields(after));
        Assert.Equal(
            (before.CreatedById, before.CreatedAt, before.ShipId, before.ReportedDepartureId, ProblemStatus.Open),
            (after.CreatedById, after.CreatedAt, after.ShipId, after.ReportedDepartureId, after.Status));
    }

    // At 09:00 M/S Nordvind is on the crossing that arrives at 10:45. From then on the next departure is current,
    // and the creator's shift has ended.
    [Theory]
    [Trait("Krav", "AK-1.3.1")]
    [Trait("Krav", "AK-1.3.3")]
    [InlineData("01:44:59", HttpStatusCode.OK)]
    [InlineData("01:45:00", HttpStatusCode.Forbidden)]
    public async Task The_creator_may_not_correct_the_problem_when_the_next_departure_is_current(
        string later, HttpStatusCode expected)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        api.Time.Advance(TimeSpan.Parse(later, CultureInfo.InvariantCulture));
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await PutAsync(malin, id, UpdateJson);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Forbidden)
        {
            await AssertOnlyTheShiftLeaderAsync(response);
            Assert.Equal(AsCreated, Fields(await FindAsync(api, id)));
        }
        else
        {
            Assert.Equal(Updated, Fields(await FindAsync(api, id)));
        }
    }

    // The problem is created at 08:00 in Stockholm, an hour before the tests start, as in the criterion. 15:59:59 is
    // within the eight hours, and 16:00:00 is not.
    [Theory]
    [Trait("Krav", "AK-1.3.2")]
    [InlineData("06:59:59", HttpStatusCode.OK)]
    [InlineData("07:00:00", HttpStatusCode.Forbidden)]
    public async Task The_creator_in_a_terminal_corrects_the_problem_for_eight_hours(
        string later, HttpStatusCode expected)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await InsertInGothenburgAsync(api, SeedAccounts.PatrikHolm, ApiFactory.StartTime.AddHours(-1));
        api.Time.Advance(TimeSpan.Parse(later, CultureInfo.InvariantCulture));
        var patrik = await api.LoggedInAs(SeedAccounts.PatrikHolm);

        var response = await PutAsync(patrik, id, UpdateJson);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Forbidden)
        {
            await AssertOnlyTheShiftLeaderAsync(response);
            Assert.Equal(AsCreated, Fields(await FindAsync(api, id)));
        }
        else
        {
            Assert.Equal(Updated, Fields(await FindAsync(api, id)));
        }
    }

    [Fact]
    [Trait("Krav", "AK-1.3.4")]
    public async Task Staff_may_not_correct_a_colleagues_problem_during_the_same_shift()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);
        var sara = await api.LoggedInAs(SeedAccounts.SaraEk);

        var response = await PutAsync(sara, id, UpdateJson);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertOnlyTheShiftLeaderAsync(response);
        Assert.Equal(AsCreated, Fields(await FindAsync(api, id)));
    }

    // V-4 makes the form read-only when canEdit is false.
    [Theory]
    [Trait("Krav", "AK-1.3.4")]
    [InlineData(SeedAccounts.MalinLind, true)]
    [InlineData(SeedAccounts.SaraEk, false)]
    [InlineData(SeedAccounts.HenrikBerg, true)]
    [InlineData(SeedAccounts.EvaNyman, false)]
    public async Task A_read_problem_says_whether_the_user_may_change_it(string email, bool canEdit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        var client = await api.LoggedInAs(email);

        var response = await GetAsync(client, id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(canEdit, (await ReadBodyAsync(response))["canEdit"]?.GetValue<bool>());
    }

    // The route manager reads the archive, but nobody changes a closed problem (UC-4.F1).
    [Fact]
    public async Task A_closed_problem_says_that_it_cannot_be_changed()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var eva = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Fixed);

        var response = await GetAsync(eva, id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(("Fixed", false), (Text(body, "status"), body["canEdit"]?.GetValue<bool>()));
    }

    [Fact]
    [Trait("Krav", "AK-1.3.3")]
    public async Task The_creator_reads_that_the_problem_can_no_longer_be_changed_after_the_shift()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        api.Time.Advance(TimeSpan.FromMinutes(105));
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await GetAsync(malin, id);

        Assert.False((await ReadBodyAsync(response))["canEdit"]?.GetValue<bool>());
    }

    [Fact]
    [Trait("Krav", "AK-1.3.5")]
    public async Task A_shift_leader_changes_someone_elses_problem_from_an_earlier_departure()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        api.Time.Advance(TimeSpan.FromMinutes(105));
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await PutAsync(henrik, id, UpdateJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await ReadBodyAsync(response))["canEdit"]?.GetValue<bool>());
        var after = await FindAsync(api, id);
        Assert.Equal(Updated, Fields(after));
        Assert.Equal(SeedAccounts.MalinLind, after.CreatedBy.Email);
    }

    // The shift leader in the terminal has the same rights for the terminal (KF-13).
    [Fact]
    [Trait("Krav", "AK-1.3.5")]
    public async Task A_shift_leader_in_a_terminal_changes_someone_elses_problem_after_eight_hours()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await InsertInGothenburgAsync(api, SeedAccounts.PatrikHolm, ApiFactory.StartTime.AddHours(-1));
        api.Time.Advance(TimeSpan.FromHours(8));
        var karin = await api.LoggedInAs(SeedAccounts.KarinSjo);

        var response = await PutAsync(karin, id, UpdateJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Updated, Fields(await FindAsync(api, id)));
    }

    // The answer is the same as for a problem that does not exist, so it does not tell that the problem is there.
    [Theory]
    [Trait("Abuse", "MB-1.2")]
    [InlineData(SeedAccounts.MalinLind, Nordvind, Gothenburg)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind, Sydvind)]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg, Nordvind)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg, Sydvind)]
    public async Task A_problem_on_another_unit_gives_the_same_404_as_one_that_does_not_exist_and_stays_unchanged(
        string email, string ownUnit, string otherUnit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var onOwnUnit = await api.ProblemIdAsync(ownUnit, ProblemStatus.Open);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(client, onOwnUnit)).StatusCode);
        var id = await api.ProblemIdAsync(otherUnit, ProblemStatus.Open);
        var before = Fields(await FindAsync(api, id));

        var response = await PutAsync(client, id, UpdateJson);

        await AssertSameNotFoundAsUnknownAsync(client, response);
        Assert.Equal(before, Fields(await FindAsync(api, id)));
    }

    // A closed problem is in the archive, which only the route manager reads, so it cannot be changed or reopened
    // (UC-4.F1).
    [Theory]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    public async Task A_closed_problem_gives_404_and_stays_closed(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Fixed);
        var before = await FindAsync(api, id);

        var response = await PutAsync(client, id, UpdateJson);

        await AssertSameNotFoundAsUnknownAsync(client, response);
        var after = await FindAsync(api, id);
        Assert.Equal(Fields(before), Fields(after));
        Assert.Equal((ProblemStatus.Fixed, before.ClosedAt), (after.Status, after.ClosedAt));
    }

    // A shift leader may close the problem after the change has read it and before it is saved. The change then
    // finds no open problem to save, as when it is sent after the close, and the close stays as it was.
    [Fact]
    public async Task A_problem_that_is_closed_while_it_is_changed_gives_404_and_stays_closed()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            TestServices = ClosedBetweenReadAndWrite.Use,
        };
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);

        var response = await PutAsync(malin, id, UpdateJson);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var after = await FindAsync(api, id);
        Assert.Equal(AsCreated, Fields(after));
        Assert.Equal(
            (ProblemStatus.Fixed, ClosedBetweenReadAndWrite.ClosingNote), (after.Status, after.ClosingNote));
    }

    // The role is checked before the body, so the route manager gets 403 also for a body that is not valid.
    [Theory]
    [InlineData(UpdateJson)]
    [InlineData("{}")]
    public async Task The_route_manager_gets_403_and_nothing_is_changed(string json)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        var before = Fields(await FindAsync(api, id));

        var response = await PutAsync(client, id, json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(before, Fields(await FindAsync(api, id)));
    }

    // The same rules as when the problem is logged. A null value means that the field is left out of the JSON.
    [Theory]
    [InlineData("category", null)]
    [InlineData("category", "\"Cabin, Other\"")]
    [InlineData("location", "\"   \"")]
    [InlineData("location", null)]
    [InlineData("severity", "\"Huge\"")]
    [InlineData("severity", null)]
    [InlineData("description", "\" \\t\\n \"")]
    [InlineData("description", null)]
    public async Task A_change_without_a_valid_field_gives_400_with_the_field_and_is_not_saved(
        string field, string? value)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);

        var response = await PutAsync(malin, id, UpdateJsonWith(field, value));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await ReadBodyAsync(response))["errors"]!.AsObject()
            .Select(error => error.Key.Replace("$.", "", StringComparison.Ordinal));
        Assert.Contains(field, errors, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(AsCreated, Fields(await FindAsync(api, id)));
    }

    [Theory]
    [InlineData("location", 101)]
    [InlineData("description", 501)]
    public async Task A_location_over_100_or_a_description_over_500_characters_gives_400(string field, int length)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);

        var response = await PutAsync(
            malin, id, UpdateJsonWith(field, JsonValue.Create(new string('a', length)).ToJsonString()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(AsCreated, Fields(await FindAsync(api, id)));
    }

    [Fact]
    public async Task Broken_json_gives_400_without_a_stack_trace()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);

        var response = await PutAsync(malin, id, """{ "category": "Cabin", "location": """);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotMatch(@"at [\w.`<>]+\(", body);
        Assert.DoesNotContain("Exception", body);
    }

    // The four fields of the form are all that a change sets. The status changes only when a shift leader closes the
    // problem (US-2.1).
    [Fact]
    [Trait("Abuse", "MB-2.3")]
    public async Task Fields_that_the_client_may_not_set_are_ignored_when_a_problem_is_changed()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(malin);
        var before = await FindAsync(api, id);
        var evaNyman = await UserIdAsync(api, SeedAccounts.EvaNyman);
        var json = JsonNode.Parse(UpdateJson)!.AsObject();
        json["id"] = Guid.NewGuid();
        json["status"] = "Fixed";
        json["closingNote"] = "Stängt";
        json["closedById"] = evaNyman;
        json["closedAt"] = "2020-01-02T00:00:00Z";
        json["shipId"] = await api.ShipIdAsync(Sydvind);
        json["terminalId"] = await api.TerminalIdAsync(Gothenburg);
        json["reportedDepartureId"] = 1;
        json["createdById"] = evaNyman;
        json["createdAt"] = "2020-01-01T00:00:00Z";
        json["role"] = Roles.ShiftLeader;

        var response = await PutAsync(malin, id, json.ToJsonString());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await FindAsync(api, id);
        Assert.Equal(Updated, Fields(after));
        Assert.Equal(
            (ProblemStatus.Open, before.ShipId, null, before.ReportedDepartureId, before.CreatedById, before.CreatedAt),
            (after.Status, after.ShipId, after.TerminalId, after.ReportedDepartureId, after.CreatedById,
                after.CreatedAt));
        Assert.Equal((null, null, null), (after.ClosingNote, after.ClosedById, after.ClosedAt));
    }

    [Theory]
    [InlineData("6f1c2b0e-3d4a-4f5b-8c6d-7e8f9a0b1c2d")]
    [InlineData("abc")]
    public async Task An_id_that_does_not_exist_or_is_not_a_guid_gives_404(string id)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await henrik.PutAsync(
            $"/api/problems/{id}",
            new StringContent(UpdateJson, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<Guid> CreateAsync(HttpClient client)
    {
        var response = await client.PostAsync(
            "/api/problems",
            new StringContent(CreateJson, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await ReadBodyAsync(response))["id"]!.GetValue<Guid>();
    }

    // A problem in Terminal Göteborg created at a time before the API's clock, which POST cannot do.
    private static async Task<Guid> InsertInGothenburgAsync(ApiFactory api, string createdBy, DateTimeOffset createdAt)
    {
        var terminalId = await api.TerminalIdAsync(Gothenburg);
        var userId = await UserIdAsync(api, createdBy);
        return await api.QueryDatabaseAsync(async db =>
        {
            var problem = new Problem
            {
                TerminalId = terminalId,
                Category = ProblemCategory.Cabin,
                Location = "Hytt 412",
                Severity = ProblemSeverity.Medium,
                Description = "Trasig läslampa",
                Status = ProblemStatus.Open,
                CreatedById = userId,
                CreatedAt = createdAt,
            };
            db.Problems.Add(problem);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return problem.Id;
        });
    }

    private static Task<Problem> FindAsync(ApiFactory api, Guid id) =>
        api.QueryDatabaseAsync(db => db.Problems
            .Include(p => p.CreatedBy)
            .SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));

    private static (ProblemCategory, string, ProblemSeverity, string) Fields(Problem problem) =>
        (problem.Category, problem.Location, problem.Severity, problem.Description);

    private static async Task AssertOnlyTheShiftLeaderAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(OnlyTheShiftLeader, Text(await ReadBodyAsync(response), "title"));
    }

    private static async Task AssertSameNotFoundAsUnknownAsync(HttpClient client, HttpResponseMessage response)
    {
        var unknown = await PutAsync(client, Guid.NewGuid(), UpdateJson);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(await Problems.WithoutTraceIdAsync(unknown), await Problems.WithoutTraceIdAsync(response));
    }

    // The valid change with the field set to the JSON value, or without the field when the value is null.
    private static string UpdateJsonWith(string field, string? jsonValue)
    {
        var json = JsonNode.Parse(UpdateJson)!.AsObject();
        json.Remove(field);
        if (jsonValue is not null)
        {
            json[field] = JsonNode.Parse(jsonValue);
        }

        return json.ToJsonString();
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, Guid id, string json) =>
        client.PutAsync(
            $"/api/problems/{id}",
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, Guid id) =>
        client.GetAsync($"/api/problems/{id}", TestContext.Current.CancellationToken);

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();

    private static Task<string> UserIdAsync(ApiFactory api, string email) =>
        api.QueryDatabaseAsync(db => db.Users
            .Where(u => u.Email == email)
            .Select(u => u.Id)
            .SingleAsync(TestContext.Current.CancellationToken));
}
