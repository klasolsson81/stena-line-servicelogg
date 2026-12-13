using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// PUT /api/problems/{id}/assignee (US-2.4): the shift leader says who is responsible for an open problem on the unit.
[Collection(DatabaseCollection.Name)]
public class ProblemsControllerAssignTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";
    private const string Gothenburg = "Terminal Göteborg";

    private const string JonasJson = """{ "assigneeName": "Tekniker – Jonas" }""";

    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task The_shift_leader_assigns_the_problem_and_the_status_stays_open()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);

        var response = await AssignAsync(henrik, id, JonasJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(
            (id, "Tekniker – Jonas", "Open", null),
            (body["id"]!.GetValue<Guid>(), Text(body, "assigneeName"), Text(body, "status"), Text(body, "closedByName")));
        var saved = await FindAsync(api, id);
        Assert.Equal(("Tekniker – Jonas", ProblemStatus.Open, null), (saved.AssigneeName, saved.Status, saved.ClosedAt));
    }

    // V-2 is the list and V-4 the single problem. Staff, who cannot assign, see the assignee in both.
    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task The_assignee_is_in_the_list_and_in_the_problem_for_everyone_on_the_unit()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        Assert.Equal(HttpStatusCode.OK, (await AssignAsync(henrik, id, JonasJson)).StatusCode);

        var list = await ReadBodyAsync(await malin.GetAsync("/api/problems", TestContext.Current.CancellationToken));
        var single = await ReadBodyAsync(await malin.GetAsync($"/api/problems/{id}", TestContext.Current.CancellationToken));

        var inList = list["problems"]!.AsArray().Single(p => p!["id"]!.GetValue<Guid>() == id);
        Assert.Equal("Tekniker – Jonas", Text(inList, "assigneeName"));
        Assert.Equal("Tekniker – Jonas", Text(single, "assigneeName"));
        Assert.Equal("Open", Text(single, "status"));
    }

    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task The_name_is_saved_without_the_spaces_around_it_and_replaces_the_old_one()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        await AssignAsync(henrik, id, JonasJson);

        var response = await AssignAsync(henrik, id, """{ "assigneeName": "  Tekniker – Nils \n" }""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Tekniker – Nils", (await FindAsync(api, id)).AssigneeName);
    }

    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task The_shift_leader_in_a_terminal_assigns_a_problem_in_the_terminal()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var karin = await api.LoggedInAs(SeedAccounts.KarinSjo);
        var id = await api.ProblemIdAsync(Gothenburg, ProblemStatus.Open);

        var response = await AssignAsync(karin, id, JonasJson);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Tekniker – Jonas", (await FindAsync(api, id)).AssigneeName);
    }

    // The role is checked before the body, so staff get 403 also for a body that is not valid.
    [Theory]
    [Trait("Abuse", "MB-2.1")]
    [InlineData(SeedAccounts.MalinLind, Nordvind, JonasJson)]
    [InlineData(SeedAccounts.MalinLind, Nordvind, "{}")]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg, JonasJson)]
    [InlineData(SeedAccounts.EvaNyman, Nordvind, JonasJson)]
    public async Task Staff_and_the_route_manager_get_403_and_nothing_changes(string email, string unit, string json)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Open);
        var before = (await FindAsync(api, id)).AssigneeName;

        var response = await AssignAsync(client, id, json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(before, (await FindAsync(api, id)).AssigneeName);
    }

    [Fact]
    public async Task Without_a_token_the_answer_is_401()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);

        var response = await AssignAsync(api.CreateClient(), id, JonasJson);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The answer is the same as for a problem that does not exist, so it does not tell that the problem is there.
    [Theory]
    [Trait("Abuse", "MB-1.2")]
    [InlineData(SeedAccounts.HenrikBerg, Sydvind)]
    [InlineData(SeedAccounts.HenrikBerg, Gothenburg)]
    [InlineData(SeedAccounts.KarinSjo, Nordvind)]
    public async Task A_problem_on_another_unit_gives_the_same_404_as_one_that_does_not_exist_and_is_not_changed(
        string email, string otherUnit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(otherUnit, ProblemStatus.Open);
        var before = (await FindAsync(api, id)).AssigneeName;

        var response = await AssignAsync(client, id, JonasJson);

        await AssertSameNotFoundAsUnknownAsync(client, response);
        Assert.Equal(before, (await FindAsync(api, id)).AssigneeName);
    }

    // docs/06: only open problems are assigned, and a closed one is not found, as for every other change.
    [Theory]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    public async Task A_closed_problem_gives_404_and_is_not_changed(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Fixed);
        var before = (await FindAsync(api, id)).AssigneeName;

        var response = await AssignAsync(client, id, JonasJson);

        await AssertSameNotFoundAsUnknownAsync(client, response);
        Assert.Equal(before, (await FindAsync(api, id)).AssigneeName);
    }

    [Theory]
    [InlineData("""{ "assigneeName": "" }""")]
    [InlineData("""{ "assigneeName": "   " }""")]
    [InlineData("""{ "assigneeName": null }""")]
    [InlineData("{}")]
    public async Task A_name_that_is_missing_or_only_blanks_gives_400_and_nothing_changes(string json)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        var before = (await FindAsync(api, id)).AssigneeName;

        var response = await AssignAsync(henrik, id, json);

        await AssertFieldErrorAsync(response, "assigneeName");
        Assert.Equal(before, (await FindAsync(api, id)).AssigneeName);
    }

    // PostgreSQL refuses NUL in text, so without a rule in the DTO the name was a 500 (#17).
    [Theory]
    [InlineData("a\u0000b")]
    [InlineData("a\u0007b")]
    [InlineData("a\u007Fb")]
    [InlineData("a\u0085b")]
    [Trait("Abuse", "MB-6.1")]
    public async Task A_control_character_in_the_name_gives_400_and_nothing_changes(string name)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        var before = (await FindAsync(api, id)).AssigneeName;
        var json = new JsonObject { ["assigneeName"] = name }.ToJsonString();

        var response = await AssignAsync(henrik, id, json);

        await AssertFieldErrorAsync(response, "assigneeName");
        Assert.Equal(before, (await FindAsync(api, id)).AssigneeName);
    }

    [Fact]
    public async Task A_name_over_100_characters_gives_400_and_100_is_saved()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);

        var tooLong = await AssignAsync(henrik, id, new JsonObject { ["assigneeName"] = new string('a', 101) }.ToJsonString());
        var longest = await AssignAsync(henrik, id, new JsonObject { ["assigneeName"] = new string('b', 100) }.ToJsonString());

        await AssertFieldErrorAsync(tooLong, "assigneeName");
        Assert.Equal(HttpStatusCode.OK, longest.StatusCode);
        Assert.Equal(new string('b', 100), (await FindAsync(api, id)).AssigneeName);
    }

    // The name is all that the client sets. The status, the unit and the people come from the server (MB-2.3).
    [Fact]
    [Trait("Abuse", "MB-2.3")]
    public async Task Fields_that_the_client_may_not_set_are_ignored_when_a_problem_is_assigned()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = await api.ProblemIdAsync(Nordvind, ProblemStatus.Open);
        var before = await FindAsync(api, id);
        var json = JsonNode.Parse(JonasJson)!.AsObject();
        json["status"] = "Fixed";
        json["closingNote"] = "Klart";
        json["shipId"] = await api.ShipIdAsync(Sydvind);
        json["createdById"] = "någon-annan";
        json["location"] = "Hytt 999";

        var response = await AssignAsync(henrik, id, json.ToJsonString());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await FindAsync(api, id);
        Assert.Equal(
            (before.Status, before.ClosingNote, before.ShipId, before.CreatedById, before.Location),
            (after.Status, after.ClosingNote, after.ShipId, after.CreatedById, after.Location));
        Assert.Equal("Tekniker – Jonas", after.AssigneeName);
    }

    [Theory]
    [InlineData("6f1c2b0e-3d4a-4f5b-8c6d-7e8f9a0b1c2d")]
    [InlineData("abc")]
    public async Task An_id_that_does_not_exist_or_is_not_a_guid_gives_404(string id)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await henrik.PutAsync(
            $"/api/problems/{id}/assignee",
            new StringContent(JonasJson, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static Task<HttpResponseMessage> AssignAsync(HttpClient client, Guid id, string json) =>
        client.PutAsync(
            $"/api/problems/{id}/assignee",
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static Task<Problem> FindAsync(ApiFactory api, Guid id) =>
        api.QueryDatabaseAsync(db => db.Problems.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));

    private static async Task AssertFieldErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await ReadBodyAsync(response))["errors"]!.AsObject()
            .Select(error => error.Key.Replace("$.", "", StringComparison.Ordinal));
        Assert.Contains(field, errors, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task AssertSameNotFoundAsUnknownAsync(HttpClient client, HttpResponseMessage response)
    {
        var unknown = await AssignAsync(client, Guid.NewGuid(), JonasJson);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(await Problems.WithoutTraceIdAsync(unknown), await Problems.WithoutTraceIdAsync(response));
    }

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();
}
