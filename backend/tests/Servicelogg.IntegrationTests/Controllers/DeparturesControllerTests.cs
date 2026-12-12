using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;

namespace Servicelogg.IntegrationTests.Controllers;

// US-3.3: the shift leader on a ship publishes, edits and hides passenger messages on the ship's current departure.
[Collection(DatabaseCollection.Name)]
public class DeparturesControllerTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";
    private const string MessageText = "Restaurangen på däck 7 stänger 30 minuter tidigare i dag.";

    private static readonly string[] MessageFields =
        ["authorName", "changedAt", "changedByName", "createdAt", "departureId", "id", "isHidden", "text"];

    [Fact]
    [Trait("Krav", "AK-3.3.1")]
    public async Task A_shift_leader_on_a_ship_publishes_two_messages_on_the_current_departure()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var before = await api.CountMessagesAsync(departureId);
        var exactly200 = new string('a', 200);

        var first = await PostAsync(shiftLeader, departureId, Json(MessageText));
        var second = await PostAsync(shiftLeader, departureId, Json(exactly200));

        foreach (var response in new[] { first, second })
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.Equal($"/api/public/departures/{departureId}", response.Headers.Location?.OriginalString);
        }

        var created = await ReadBodyAsync(first);
        Assert.Equal(MessageFields.Order(), created.Select(field => field.Key).Order());
        Assert.Equal(
            (departureId, MessageText, false, "Henrik Berg", api.Time.GetUtcNow(), (string?)null),
            (created["departureId"]!.GetValue<int>(), Text(created, "text"), created["isHidden"]!.GetValue<bool>(),
                Text(created, "authorName"), created["createdAt"]!.GetValue<DateTimeOffset>(),
                Text(created, "changedByName")));
        Assert.Equal(exactly200, Text(await ReadBodyAsync(second), "text"));
        Assert.Equal(before + 2, await api.CountMessagesAsync(departureId));
    }

    [Fact]
    [Trait("Krav", "AK-3.3.1")]
    public async Task The_departure_the_author_the_time_and_the_state_come_from_the_server_not_from_the_body()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var json = JsonNode.Parse(Json(MessageText))!.AsObject();
        json["departureId"] = await api.CurrentDepartureIdAsync(Sydvind);
        json["isHidden"] = true;
        json["createdById"] = "someone-else";
        json["createdAt"] = "2020-01-01T00:00:00Z";
        json["authorName"] = "Någon annan";

        var response = await PostAsync(shiftLeader, departureId, json.ToJsonString());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await ReadBodyAsync(response))["id"]!.GetValue<Guid>();
        var message = await api.QueryDatabaseAsync(db => db.PassengerMessages
            .Include(m => m.CreatedBy)
            .SingleAsync(m => m.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (departureId, false, SeedAccounts.HenrikBerg, api.Time.GetUtcNow()),
            (message.DepartureId, message.IsHidden, message.CreatedBy.Email, message.CreatedAt));
    }

    [Fact]
    [Trait("Krav", "AK-3.3.1")]
    public async Task The_text_is_saved_without_the_spaces_around_it_and_otherwise_unchanged()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        const string text = "Kaffe & te <gratis> i \"loungen\"";

        var response = await PostAsync(shiftLeader, departureId, Json($"  {text}  "));

        Assert.Equal(text, Text(await ReadBodyAsync(response), "text"));
    }

    [Fact]
    [Trait("Krav", "AK-3.3.2")]
    public async Task The_shift_leader_edits_a_message_and_the_server_records_who_changed_it_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var id = await api.VisibleMessageIdAsync(departureId);
        api.Time.Advance(TimeSpan.FromMinutes(5));

        var response = await PutAsync(shiftLeader, departureId, id, Json("  Restaurangen stänger kl. 20.  "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(MessageFields.Order(), body.Select(field => field.Key).Order());
        Assert.Equal(
            (id, "Restaurangen stänger kl. 20.", "Henrik Berg", api.Time.GetUtcNow()),
            (body["id"]!.GetValue<Guid>(), Text(body, "text"), Text(body, "changedByName"),
                body["changedAt"]!.GetValue<DateTimeOffset>()));
        var message = await api.QueryDatabaseAsync(db => db.PassengerMessages
            .Include(m => m.ChangedBy)
            .SingleAsync(m => m.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            ("Restaurangen stänger kl. 20.", SeedAccounts.HenrikBerg, api.Time.GetUtcNow(), false),
            (message.Text, message.ChangedBy?.Email, message.ChangedAt, message.IsHidden));
    }

    [Fact]
    [Trait("Krav", "AK-3.3.2")]
    public async Task The_shift_leader_hides_a_message_and_it_stays_in_the_database_as_hidden()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var id = await api.VisibleMessageIdAsync(departureId);
        var before = await api.CountMessagesAsync(departureId);
        api.Time.Advance(TimeSpan.FromMinutes(5));

        var response = await HideAsync(shiftLeader, departureId, id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var message = await api.QueryDatabaseAsync(db => db.PassengerMessages
            .Include(m => m.ChangedBy)
            .SingleAsync(m => m.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (true, SeedAccounts.HenrikBerg, api.Time.GetUtcNow()),
            (message.IsHidden, message.ChangedBy?.Email, message.ChangedAt));
        Assert.Equal(before, await api.CountMessagesAsync(departureId));
    }

    [Theory]
    [Trait("Krav", "AK-3.3.3")]
    [InlineData(201)]
    [InlineData(0)]
    public async Task A_message_of_201_characters_or_an_empty_one_gives_400_and_nothing_is_saved(int length)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var before = await api.CountMessagesAsync(departureId);

        var response = await PostAsync(shiftLeader, departureId, Json(new string('a', length)));

        await AssertBadRequestForTextAsync(response);
        Assert.Equal(before, await api.CountMessagesAsync(departureId));
    }

    [Theory]
    [Trait("Krav", "AK-3.3.3")]
    [InlineData("""{ "text": "   " }""")]
    [InlineData("{}")]
    public async Task A_text_of_only_spaces_or_no_text_gives_400(string json)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);

        var response = await PostAsync(shiftLeader, departureId, json);

        await AssertBadRequestForTextAsync(response);
    }

    [Fact]
    [Trait("Krav", "AK-3.3.3")]
    public async Task An_edit_to_201_characters_gives_400_and_the_text_stays()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var id = await api.VisibleMessageIdAsync(departureId);
        var before = await api.MessageTextAsync(id);

        var response = await PutAsync(shiftLeader, departureId, id, Json(new string('a', 201)));

        await AssertBadRequestForTextAsync(response);
        Assert.Equal(before, await api.MessageTextAsync(id));
    }

    [Theory]
    [Trait("Krav", "AK-3.3.4")]
    [Trait("Abuse", "MB-2.2")]
    [InlineData(SeedAccounts.MalinLind)]
    [InlineData(SeedAccounts.PatrikHolm)]
    [InlineData(SeedAccounts.KarinSjo)]
    public async Task Staff_and_the_shift_leader_in_a_terminal_get_403_and_no_message_is_saved(string email)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var id = await api.VisibleMessageIdAsync(departureId);
        var before = await api.CountMessagesAsync();
        var text = await api.MessageTextAsync(id);

        var post = await PostAsync(client, departureId, Json(MessageText));
        var put = await PutAsync(client, departureId, id, Json(MessageText));
        var hide = await HideAsync(client, departureId, id);
        var list = await client.GetAsync("/api/departures", TestContext.Current.CancellationToken);

        foreach (var response in new[] { post, put, hide, list })
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        Assert.Equal(before, await api.CountMessagesAsync());
        Assert.Equal((text, false), (await api.MessageTextAsync(id), await api.IsHiddenAsync(id)));
    }

    // The role is checked before the body, so a body that is not valid gives 403 too, not 400.
    [Theory]
    [Trait("Krav", "AK-3.3.4")]
    [InlineData(SeedAccounts.EvaNyman, MessageText)]
    [InlineData(SeedAccounts.MalinLind, "")]
    public async Task The_role_is_checked_before_the_body(string email, string text)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var before = await api.CountMessagesAsync();

        var response = await PostAsync(client, departureId, Json(text));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await api.CountMessagesAsync());
    }

    [Fact]
    [Trait("Abuse", "MB-3.1")]
    public async Task Without_a_token_every_endpoint_gives_401_and_nothing_is_saved()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = api.CreateClient();
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var id = await api.VisibleMessageIdAsync(departureId);
        var before = await api.CountMessagesAsync();

        var responses = new[]
        {
            await PostAsync(client, departureId, Json(MessageText)),
            await PutAsync(client, departureId, id, Json(MessageText)),
            await HideAsync(client, departureId, id),
            await client.GetAsync("/api/departures", TestContext.Current.CancellationToken),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode));
        Assert.Equal(before, await api.CountMessagesAsync());
        Assert.False(await api.IsHiddenAsync(id));
    }

    // A departure on another ship gives the same 404 as one that does not exist (docs/06, Svar när något nekas).
    [Fact]
    public async Task A_departure_on_another_ship_or_one_that_does_not_exist_gives_404()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var sydvindDeparture = await api.CurrentDepartureIdAsync(Sydvind);
        var sydvindMessage = await api.VisibleMessageIdAsync(sydvindDeparture);
        var before = await api.CountMessagesAsync();

        var responses = new[]
        {
            await PostAsync(shiftLeader, sydvindDeparture, Json(MessageText)),
            await PutAsync(shiftLeader, sydvindDeparture, sydvindMessage, Json(MessageText)),
            await HideAsync(shiftLeader, sydvindDeparture, sydvindMessage),
            await PostAsync(shiftLeader, 999_999, Json(MessageText)),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(before, await api.CountMessagesAsync());
        Assert.False(await api.IsHiddenAsync(sydvindMessage));
    }

    [Fact]
    public async Task A_message_that_does_not_belong_to_the_departure_gives_404()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var sydvindMessage = await api.VisibleMessageIdAsync(await api.CurrentDepartureIdAsync(Sydvind));

        var put = await PutAsync(shiftLeader, departureId, sydvindMessage, Json(MessageText));
        var hide = await HideAsync(shiftLeader, departureId, sydvindMessage);
        var unknown = await HideAsync(shiftLeader, departureId, Guid.NewGuid());

        Assert.All(
            new[] { put, hide, unknown }, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.False(await api.IsHiddenAsync(sydvindMessage));
    }

    // Messages are written only on the ship's current departure, so a later one and one that has arrived give 409.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public async Task Another_departure_on_the_own_ship_gives_409(int step)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var current = await api.CurrentDepartureIdAsync(Nordvind);
        var other = await api.DepartureIdNextToAsync(Nordvind, step);
        var currentMessage = await api.VisibleMessageIdAsync(current);
        var before = await api.CountMessagesAsync();

        var post = await PostAsync(shiftLeader, other, Json(MessageText));
        var put = await PutAsync(shiftLeader, other, currentMessage, Json(MessageText));
        var hide = await HideAsync(shiftLeader, other, currentMessage);

        Assert.All(new[] { post, put, hide }, response =>
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        });
        Assert.Equal(before, await api.CountMessagesAsync());
    }

    // A hidden message is outside what the shift leader can change, like a closed problem. Neither a change nor a second
    // hide writes over who hid it and when (docs/hotmodell.md, G-1 Repudiation).
    [Fact]
    [Trait("Krav", "AK-3.3.2")]
    public async Task A_hidden_message_cannot_be_changed_and_keeps_who_hid_it_and_when()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var id = await api.VisibleMessageIdAsync(departureId);
        var text = await api.MessageTextAsync(id);
        api.Time.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(HttpStatusCode.NoContent, (await HideAsync(shiftLeader, departureId, id)).StatusCode);
        var hiddenAt = api.Time.GetUtcNow();
        api.Time.Advance(TimeSpan.FromMinutes(5));

        var change = await PutAsync(shiftLeader, departureId, id, Json("Restaurangen stänger kl. 20."));
        var hideAgain = await HideAsync(shiftLeader, departureId, id);

        Assert.Equal(
            (HttpStatusCode.NotFound, HttpStatusCode.NoContent), (change.StatusCode, hideAgain.StatusCode));
        var message = await api.QueryDatabaseAsync(db => db.PassengerMessages
            .Include(m => m.ChangedBy)
            .SingleAsync(m => m.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (text, true, SeedAccounts.HenrikBerg, hiddenAt),
            (message.Text, message.IsHidden, message.ChangedBy?.Email, message.ChangedAt));
    }

    // The message can no longer be changed when the departure has arrived and the next one is current.
    [Fact]
    public async Task A_message_on_a_departure_that_has_arrived_can_no_longer_be_changed()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var departureId = await api.CurrentDepartureIdAsync(Nordvind);
        var id = await api.VisibleMessageIdAsync(departureId);

        // 11:00 in Stockholm: the 07:30 departure arrived at 10:45. The login comes after, since a token lasts 15
        // minutes.
        api.Time.Advance(TimeSpan.FromHours(2));
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var response = await HideAsync(shiftLeader, departureId, id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.False(await api.IsHiddenAsync(id));
    }

    [Fact]
    [Trait("Krav", "AK-3.3.1")]
    public async Task The_shift_leader_gets_the_current_departure_and_the_rest_of_its_day_with_every_message()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var shiftLeader = await api.LoggedInAs(SeedAccounts.HenrikBerg);
        var current = await api.CurrentDepartureIdAsync(Nordvind);

        var response = await shiftLeader.GetAsync("/api/departures", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var departures = (await response.Content.ReadFromJsonAsync<JsonArray>(TestContext.Current.CancellationToken))!;

        // At 09:00 in Stockholm the 07:30 departure is at sea, and 12:00, 16:30 and 21:00 are left of the day.
        Assert.Equal(4, departures.Count);
        var first = departures[0]!.AsObject();
        Assert.Equal(
            ["arrivesAt", "code", "departsAt", "from", "id", "isCurrent", "messages", "to"],
            first.Select(field => field.Key).Order());
        Assert.Equal(
            (current, true, "Terminal Göteborg", "Terminal Frederikshavn"),
            (first["id"]!.GetValue<int>(), first["isCurrent"]!.GetValue<bool>(), Text(first, "from"),
                Text(first, "to")));
        Assert.All(departures.Skip(1), d => Assert.False(d!["isCurrent"]!.GetValue<bool>()));

        // The seed has three messages on the current departure, one of them hidden. The list shows them all.
        var messages = first["messages"]!.AsArray();
        Assert.Equal(3, messages.Count);
        Assert.Single(messages, m => m!["isHidden"]!.GetValue<bool>());
        Assert.All(messages, m => Assert.Equal(MessageFields.Order(), m!.AsObject().Select(f => f.Key).Order()));
        Assert.All(departures.Skip(1), d => Assert.Empty(d!["messages"]!.AsArray()));
    }

    private static string Json(string text) => new JsonObject { ["text"] = text }.ToJsonString();

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, int departureId, string json) =>
        client.PostAsync(
            $"/api/departures/{departureId}/messages",
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, int departureId, Guid id, string json) =>
        client.PutAsync(
            $"/api/departures/{departureId}/messages/{id}",
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> HideAsync(HttpClient client, int departureId, Guid id) =>
        client.PostAsync(
            $"/api/departures/{departureId}/messages/{id}/hide", null, TestContext.Current.CancellationToken);

    private static async Task AssertBadRequestForTextAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await ReadBodyAsync(response))["errors"]!.AsObject().Select(error => error.Key);
        Assert.Contains("text", errors, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();
}
