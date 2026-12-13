using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// GET /api/problems/similar: the open problems on the user's unit that look like the one in V-3 (US-1.4).
[Collection(DatabaseCollection.Name)]
public class SimilarProblemsTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Gothenburg = "Terminal Göteborg";

    // The seed has an open Cabin problem in "Hytt 402" on M/S Nordvind, and closed ones in the same place (AK-1.4.1).
    [Theory]
    [Trait("Krav", "AK-1.4.1")]
    [InlineData("Hytt 402")]
    [InlineData("  hytt 402 ")]
    [InlineData("HYTT 402")]
    public async Task Staff_get_the_open_problem_with_the_same_category_and_the_same_location_once_normalized(
        string location)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await GetSimilarAsync(client, "Cabin", location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var problems = await ReadAsync(response);
        var problem = Assert.Single(problems);
        Assert.Equal(
            (Nordvind, "Cabin", "Hytt 402", "Open"),
            (Text(problem, "unitName"), Text(problem, "category"), Text(problem, "location"), Text(problem, "status")));
    }

    [Fact]
    [Trait("Krav", "AK-1.4.1")]
    public async Task A_shift_leader_gets_the_same_answer_as_staff()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var forStaff = await ReadAsync(await GetSimilarAsync(malin, "Cabin", "Hytt 402"));
        var forShiftLeader = await ReadAsync(await GetSimilarAsync(henrik, "Cabin", "Hytt 402"));

        Assert.Single(forStaff);
        Assert.Equal(forStaff.Select(p => Text(p, "id")), forShiftLeader.Select(p => Text(p, "id")));
    }

    // The seed has Cabin problems in "Hytt 7312" that are closed, and several others in other places and categories.
    [Theory]
    [Trait("Krav", "AK-1.4.1")]
    [InlineData("Cleaning", "Hytt 402")]
    [InlineData("Cabin", "Hytt 40")]
    [InlineData("Cabin", "Hytt 4020")]
    public async Task Another_category_or_another_location_gives_an_empty_list(string category, string location)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await GetSimilarAsync(client, category, location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ReadAsync(response));
    }

    // The seed has Hytt 402 closed several times. Once the open one is closed, nothing is left to warn about.
    [Fact]
    [Trait("Krav", "AK-1.4.1")]
    public async Task A_closed_problem_is_not_similar()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var id = Text(Assert.Single(await ReadAsync(await GetSimilarAsync(malin, "Cabin", "Hytt 402"))), "id");
        var closed = await henrik.PostAsJsonAsync(
            $"/api/problems/{id}/close",
            new { status = "Fixed", closingNote = "Bytt packning" },
            TestContext.Current.CancellationToken);
        closed.EnsureSuccessStatusCode();

        var response = await GetSimilarAsync(malin, "Cabin", "Hytt 402");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ReadAsync(response));
    }

    // Only the problems on the user's own unit count, and a ship and a terminal are separate units (MB-1.1).
    [Theory]
    [Trait("Abuse", "MB-1.1")]
    [InlineData(SeedAccounts.AndersVik, "Cabin", "Hytt 402")]
    [InlineData(SeedAccounts.PatrikHolm, "Cabin", "Hytt 402")]
    [InlineData(SeedAccounts.MetteLund, "Cleaning", "Väntehallen")]
    public async Task A_problem_on_another_unit_is_not_similar(string email, string category, string location)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);

        var response = await GetSimilarAsync(client, category, location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ReadAsync(response));
    }

    // Göteborg's open Cleaning problem is in "Väntehallen", and the match does not depend on the case of å, ä and ö.
    [Fact]
    [Trait("Krav", "AK-1.4.1")]
    public async Task A_terminal_finds_its_own_open_problem_also_when_the_case_differs_for_letters_outside_ascii()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.PatrikHolm);

        var response = await GetSimilarAsync(client, "Cleaning", " VÄNTEHALLEN ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var problem = Assert.Single(await ReadAsync(response));
        Assert.Equal((Gothenburg, "Väntehallen"), (Text(problem, "unitName"), Text(problem, "location")));
    }

    // The unit is in the token. A unit in the query or in a header changes nothing (MB-1.3).
    [Fact]
    [Trait("Abuse", "MB-1.3")]
    public async Task A_unit_in_the_query_or_a_header_is_ignored()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.AndersVik);
        var nordvind = await api.ShipIdAsync(Nordvind);
        using var request = new HttpRequestMessage(
            HttpMethod.Get, $"/api/problems/similar?category=Cabin&location=Hytt%20402&shipId={nordvind}");
        request.Headers.Add("X-Ship-Id", nordvind.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ReadAsync(response));
    }

    [Fact]
    public async Task The_route_manager_gets_403()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await GetSimilarAsync(client, "Cabin", "Hytt 402");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Without_a_token_the_answer_is_401()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await GetSimilarAsync(api.CreateClient(), "Cabin", "Hytt 402");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The query is checked before anything is read, and the answer says which field is wrong.
    [Theory]
    [InlineData("", "category")]
    [InlineData("?location=Hytt%20402", "category")]
    [InlineData("?category=Cabin", "location")]
    [InlineData("?category=Cabin&location=", "location")]
    [InlineData("?category=Cabin&location=%20%20", "location")]
    [InlineData("?category=Safety&location=Hytt%20402", "category")]
    [InlineData("?category=1&location=Hytt%20402", "category")]
    [InlineData("?category=Cabin,Other&location=Hytt%20402", "category")]
    public async Task A_missing_or_invalid_query_gives_400_with_the_field(string query, string field)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await client.GetAsync($"/api/problems/similar{query}", TestContext.Current.CancellationToken);

        await AssertFieldErrorAsync(response, field);
    }

    [Fact]
    public async Task A_location_over_100_characters_gives_400()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await GetSimilarAsync(client, "Cabin", new string('a', 101));

        await AssertFieldErrorAsync(response, "location");
    }

    private static Task<HttpResponseMessage> GetSimilarAsync(HttpClient client, string category, string location) =>
        client.GetAsync(
            $"/api/problems/similar?category={Uri.EscapeDataString(category)}&location={Uri.EscapeDataString(location)}",
            TestContext.Current.CancellationToken);

    private static async Task<List<JsonNode>> ReadAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonArray>(TestContext.Current.CancellationToken))!
            .Select(problem => problem!)
            .ToList();

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();

    private static async Task AssertFieldErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;
        Assert.Contains(field, body["errors"]!.AsObject().Select(e => e.Key), StringComparer.OrdinalIgnoreCase);
    }
}
