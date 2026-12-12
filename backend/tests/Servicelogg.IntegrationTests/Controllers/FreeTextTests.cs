using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Servicelogg.Api.Data.Seed;

namespace Servicelogg.IntegrationTests.Controllers;

// The free text fields of every request DTO: location and description of a problem, the closing note and the text of
// a handover note, the text of a passenger message, and the e-mail at login. PostgreSQL refuses NUL in text, so without
// a rule in the DTO it became a 500 (#17, MB-6.1, MB-6.2, MB-6.3).
[Collection(DatabaseCollection.Name)]
public class FreeTextTests(PostgresFixture postgres)
{
    private const string Valid = "Trasig läslampa";

    // NUL, which PostgreSQL refuses, another C0 control character, DEL and a C1 control character.
    public static TheoryData<string> ControlCharacters => ["a\u0000b", "a\u0007b", "a\u007Fb", "a\u0085b"];

    [Theory]
    [MemberData(nameof(ControlCharacters))]
    [Trait("Abuse", "MB-6.1")]
    public async Task A_control_character_in_a_new_problem_gives_400(string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var before = await api.CountProblemsAsync();

        var location = await SendAsync(client, HttpMethod.Post, "/api/problems", ProblemJson(text, Valid));
        var description = await SendAsync(client, HttpMethod.Post, "/api/problems", ProblemJson(Valid, text));

        await AssertBadRequestForAsync(location, "location");
        await AssertBadRequestForAsync(description, "description");
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    [Theory]
    [MemberData(nameof(ControlCharacters))]
    [Trait("Abuse", "MB-6.1")]
    public async Task A_control_character_in_a_corrected_problem_gives_400(string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var id = await CreateAsync(client);

        var response = await SendAsync(client, HttpMethod.Put, $"/api/problems/{id}", ProblemJson(Valid, text));

        await AssertBadRequestForAsync(response, "description");
    }

    [Theory]
    [MemberData(nameof(ControlCharacters))]
    [Trait("Abuse", "MB-6.1")]
    public async Task A_control_character_in_the_closing_note_gives_400(string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var id = await CreateAsync(await api.LoggedInAs(SeedAccounts.MalinLind));
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var json = new JsonObject { ["status"] = "Fixed", ["closingNote"] = text }.ToJsonString();

        var response = await SendAsync(henrik, HttpMethod.Post, $"/api/problems/{id}/close", json);

        await AssertBadRequestForAsync(response, "closingNote");
    }

    [Theory]
    [MemberData(nameof(ControlCharacters))]
    [Trait("Abuse", "MB-6.1")]
    public async Task A_control_character_in_a_handover_note_gives_400(string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);

        var response = await SendAsync(
            henrik, HttpMethod.Post, "/api/handover-notes", new JsonObject { ["text"] = text }.ToJsonString());

        await AssertBadRequestForAsync(response, "text");
    }

    [Theory]
    [MemberData(nameof(ControlCharacters))]
    [Trait("Abuse", "MB-6.3")]
    public async Task A_control_character_in_a_passenger_message_gives_400(string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var henrik = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync("M/S Nordvind");
        var path = $"/api/departures/{departureId}/messages";
        var created = await SendAsync(henrik, HttpMethod.Post, path, MessageJson(Valid));
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!["id"]!;
        var before = await api.CountMessagesAsync(departureId);

        var published = await SendAsync(henrik, HttpMethod.Post, path, MessageJson(text));
        var edited = await SendAsync(henrik, HttpMethod.Put, $"{path}/{id}", MessageJson(text));

        await AssertBadRequestForAsync(published, "text");
        await AssertBadRequestForAsync(edited, "text");
        Assert.Equal(before, await api.CountMessagesAsync(departureId));
    }

    // The login is open without a token, so anyone on the internet could make it fail.
    [Theory]
    [MemberData(nameof(ControlCharacters))]
    [Trait("Abuse", "MB-6.2")]
    public async Task A_control_character_in_the_login_email_gives_400(string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var json = new JsonObject { ["email"] = text, ["password"] = SeedAccounts.Password }.ToJsonString();

        var response = await SendAsync(api.CreateClient(), HttpMethod.Post, "/api/auth/login", json);

        await AssertBadRequestForAsync(response, "email");
    }

    // A text area gives line breaks, and a pasted text can have a tab, so they are not control characters here.
    [Fact]
    public async Task Line_breaks_and_tabs_are_allowed_in_free_text()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        const string text = "Rad ett\r\nRad två\n\tindragen";

        var problem = await SendAsync(client, HttpMethod.Post, "/api/problems", ProblemJson(Valid, text));
        var note = await SendAsync(
            client, HttpMethod.Post, "/api/handover-notes", new JsonObject { ["text"] = text }.ToJsonString());

        Assert.Equal(
            (HttpStatusCode.Created, HttpStatusCode.Created),
            (problem.StatusCode, note.StatusCode));
    }

    private static string ProblemJson(string location, string description) =>
        new JsonObject
        {
            ["category"] = "Cabin",
            ["location"] = location,
            ["severity"] = "Medium",
            ["description"] = description,
        }.ToJsonString();

    private static string MessageJson(string text) => new JsonObject { ["text"] = text }.ToJsonString();

    private static async Task<Guid> CreateAsync(HttpClient client)
    {
        var response = await SendAsync(client, HttpMethod.Post, "/api/problems", ProblemJson("Hytt 412", Valid));
        response.EnsureSuccessStatusCode();
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        return problem!["id"]!.GetValue<Guid>();
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string json) =>
        client.SendAsync(
            new HttpRequestMessage(method, path) { Content = new StringContent(json, Encoding.UTF8, "application/json") },
            TestContext.Current.CancellationToken);

    private static async Task AssertBadRequestForAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        var errors = body!["errors"]!.AsObject().Select(error => error.Key);
        Assert.Contains(field, errors, StringComparer.OrdinalIgnoreCase);
    }
}
