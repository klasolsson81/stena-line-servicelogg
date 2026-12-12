using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

// The seed's archive goes back 395 days on all four units. Nordvind has Hytt 3105 from 364 days ago and Bildäck
// from 10 days ago, and the tests add the problems that they need to know exactly (AK-3.2.1, AK-3.2.2).
[Collection(DatabaseCollection.Name)]
public partial class ArchiveControllerTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Problems_that_were_created_364_and_10_days_ago_are_both_found_on_the_ship_with_their_data()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var now = api.Time.GetUtcNow();
        await AddClosedAsync(api, Nordvind, "Arkivtest gammalt", now.AddDays(-364), "Rengjort filtret");
        await AddClosedAsync(api, Nordvind, "Arkivtest nytt", now.AddDays(-10), "Bytt lampan");
        await AddClosedAsync(api, Sydvind, "Arkivtest annat fartyg", now.AddDays(-10), "Bytt lampan");

        var page = await SearchAsync(client, $"?shipId={await api.ShipIdAsync(Nordvind)}&q=Arkivtest");

        Assert.Equal(2, page["totalCount"]!.GetValue<int>());
        var items = Items(page);
        Assert.Equal(["Arkivtest nytt", "Arkivtest gammalt"], items.Select(item => Text(item, "location")));
        var old = items[1];
        Assert.Equal(
            (Nordvind, "Cabin", "Testproblem", "Fixed", "Rengjort filtret"),
            (Text(old, "unitName"), Text(old, "category"), Text(old, "description"), Text(old, "status"),
                Text(old, "closingNote")));
        Assert.Equal(now.AddDays(-364), old["createdAt"]!.GetValue<DateTimeOffset>());
        Assert.Equal(now.AddDays(-364).AddHours(2), old["closedAt"]!.GetValue<DateTimeOffset>());
        Assert.NotNull(Text(old, "createdByName"));
        Assert.NotNull(Text(old, "closedByName"));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_seeded_problem_from_364_days_ago_is_in_the_archive_with_its_closing_note()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var page = await SearchAsync(client, $"?shipId={await api.ShipIdAsync(Nordvind)}&q=Hytt 3105");

        var item = Assert.Single(Items(page));
        Assert.Equal(
            ("Hytt 3105", "Fönstret i hytten är immigt", "Rengjort ventilationen", "Fixed"),
            (Text(item, "location"), Text(item, "description"), Text(item, "closingNote"), Text(item, "status")));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_category_narrows_the_archive()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var all = await SearchAsync(client, "?pageSize=50");
        var cabins = await SearchAsync(client, "?category=Cabin&pageSize=50");

        Assert.True(cabins["totalCount"]!.GetValue<int>() < all["totalCount"]!.GetValue<int>());
        Assert.NotEmpty(Items(cabins));
        Assert.All(Items(cabins), item => Assert.Equal("Cabin", Text(item, "category")));
    }

    [Theory]
    [InlineData("ventilationen", "Hytt 3105")]
    [InlineData("immigt", "Hytt 3105")]
    [InlineData("HYTT 3105", "Hytt 3105")]
    [InlineData("lysrör", "Bildäck")]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Free_text_finds_the_place_the_description_and_the_closing_note_without_regard_to_case(
        string text, string expectedLocation)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var page = await SearchAsync(client, $"?q={Uri.EscapeDataString(text)}&pageSize=50");

        Assert.Contains(Items(page), item => Text(item, "location") == expectedLocation);
        Assert.All(Items(page), item => Assert.Contains(
            text, string.Join(' ', Text(item, "location"), Text(item, "description"), Text(item, "closingNote")),
            StringComparison.OrdinalIgnoreCase));
    }

    // % and _ are wildcards in LIKE, and in a search text they are only characters.
    // The percent sign, the underscore and the backslash are text in the search, and nothing else.
    [Theory]
    [InlineData("%", 1)]
    [InlineData("_", 0)]
    [InlineData("\\", 1)]
    [InlineData("C:\\temp", 1)]
    [InlineData("\\%", 0)]
    [InlineData("100\\%", 0)]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Wildcard_characters_in_the_search_text_match_nothing_but_themselves(string text, int hits)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var createdAt = api.Time.GetUtcNow().AddDays(-3);
        await AddClosedAsync(api, Nordvind, "Plats 100% säker", createdAt, "Klart");
        await AddClosedAsync(api, Nordvind, "Plats med fil", createdAt, "Filen ligger i C:\\temp");

        var page = await SearchAsync(client, $"?q={Uri.EscapeDataString(text)}");

        Assert.Equal(hits, page["totalCount"]!.GetValue<int>());
    }

    // Problems that were closed at the same time are ordered by their id, so that a page never repeats or skips one.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Problems_closed_at_the_same_time_are_in_the_order_of_their_ids_across_pages()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var createdAt = api.Time.GetUtcNow().AddDays(-3);
        for (var i = 0; i < 5; i++)
        {
            await AddClosedAsync(api, Nordvind, $"Samtidigt {i}", createdAt, "Klart");
        }

        var all = Items(await SearchAsync(client, "?q=Samtidigt&pageSize=50")).Select(item => Text(item, "id")!).ToList();
        var pages = new List<string>();
        foreach (var page in new[] { 1, 2, 3 })
        {
            pages.AddRange(Items(await SearchAsync(client, $"?q=Samtidigt&page={page}&pageSize=2"))
                .Select(item => Text(item, "id")!));
        }

        // Postgres orders uuid by its bytes, which is the order of the lower case text of the id.
        Assert.Equal(all.Order(StringComparer.Ordinal), all);
        Assert.Equal(all, pages);
        Assert.Equal(5, pages.Distinct().Count());
    }

    // The last day that a date can be gives a period without an end, and not a 500.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_period_that_ends_on_the_last_possible_day_is_valid()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var page = await SearchAsync(client, "?to=9999-12-31");

        Assert.True(page["totalCount"]!.GetValue<int>() > 0);
    }

    // Open is not a status in the archive, so it is not in the list of what the status may be either.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_message_for_a_wrong_status_lists_the_closed_statuses_only()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await client.GetAsync("/api/archive?status=Closed", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var message = (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!
            ["errors"]!["status"]![0]!.GetValue<string>();
        Assert.Contains("Fixed", message);
        Assert.Contains("CannotBeFixedOnboard", message);
        Assert.DoesNotContain("Open", message);
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Only_closed_problems_are_in_the_archive_and_the_latest_closed_comes_first()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var closed = await api.QueryDatabaseAsync(db => db.Problems
            .CountAsync(p => p.Status != ProblemStatus.Open, TestContext.Current.CancellationToken));
        Assert.True(await api.CountProblemsAsync() > closed);

        var page = await SearchAsync(client, "?pageSize=50");

        Assert.Equal(closed, page["totalCount"]!.GetValue<int>());
        Assert.DoesNotContain(Items(page), item => Text(item, "status") == "Open");
        var closedAt = Items(page).Select(item => item["closedAt"]!.GetValue<DateTimeOffset>()).ToList();
        Assert.Equal(closedAt.OrderByDescending(time => time), closedAt);
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Pages_follow_each_other_without_gaps_and_the_total_is_the_same()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var first = await SearchAsync(client, "?page=1&pageSize=5");
        var second = await SearchAsync(client, "?page=2&pageSize=5");
        var both = await SearchAsync(client, "?page=1&pageSize=10");

        Assert.Equal(5, Items(first).Count);
        Assert.Equal((2, 5), (second["page"]!.GetValue<int>(), second["pageSize"]!.GetValue<int>()));
        Assert.Equal(first["totalCount"]!.GetValue<int>(), second["totalCount"]!.GetValue<int>());
        Assert.Equal(
            Items(both).Select(item => Text(item, "id")),
            Items(first).Concat(Items(second)).Select(item => Text(item, "id")));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Without_page_and_page_size_the_first_twenty_come()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var page = await SearchAsync(client, "");

        Assert.Equal((1, 20, 20), (page["page"]!.GetValue<int>(), page["pageSize"]!.GetValue<int>(), Items(page).Count));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_page_after_the_last_is_empty_and_still_has_the_total()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var page = await SearchAsync(client, "?page=100000&pageSize=50");

        Assert.Empty(Items(page));
        Assert.True(page["totalCount"]!.GetValue<int>() > 0);
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_status_narrows_the_archive_to_one_way_of_closing()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var page = await SearchAsync(client, "?status=CannotBeFixedOnboard&pageSize=50");

        Assert.NotEmpty(Items(page));
        Assert.All(Items(page), item => Assert.Equal("CannotBeFixedOnboard", Text(item, "status")));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_terminal_gives_only_its_own_problems()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var terminalId = await api.TerminalIdAsync("Terminal Göteborg");

        var page = await SearchAsync(client, $"?terminalId={terminalId}&pageSize=50");

        Assert.NotEmpty(Items(page));
        Assert.All(Items(page), item =>
            Assert.Equal(("Terminal", "Terminal Göteborg"), (Text(item, "unitType"), Text(item, "unitName"))));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_ship_gives_only_its_own_problems_and_not_a_terminal_with_the_same_id()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var shipId = await api.ShipIdAsync(Sydvind);

        var page = await SearchAsync(client, $"?shipId={shipId}&pageSize=50");

        Assert.NotEmpty(Items(page));
        Assert.All(Items(page), item => Assert.Equal(("Ship", Sydvind), (Text(item, "unitType"), Text(item, "unitName"))));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_ship_that_does_not_exist_is_an_empty_archive()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var page = await SearchAsync(client, "?shipId=99999");

        Assert.Empty(Items(page));
        Assert.Equal(0, page["totalCount"]!.GetValue<int>());
    }

    // from and to are whole days in UTC, and the closing time decides, not the creation time.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_period_takes_the_problems_closed_those_days_and_both_ends_are_in_it()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var day = new DateTimeOffset(2026, 3, 10, 0, 0, 0, TimeSpan.Zero);
        await AddClosedAtAsync(api, "Datumtest före", day.AddSeconds(-1));
        await AddClosedAtAsync(api, "Datumtest början", day);
        await AddClosedAtAsync(api, "Datumtest slut", day.AddDays(1).AddSeconds(-1));
        await AddClosedAtAsync(api, "Datumtest efter", day.AddDays(1));

        var page = await SearchAsync(client, "?q=Datumtest&from=2026-03-10&to=2026-03-10");

        Assert.Equal(
            ["Datumtest slut", "Datumtest början"], Items(page).Select(item => Text(item, "location")));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_period_without_an_end_or_without_a_start_is_open_on_that_side()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        await AddClosedAtAsync(api, "Datumtest mars", new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero));
        await AddClosedAtAsync(api, "Datumtest maj", new DateTimeOffset(2026, 5, 10, 12, 0, 0, TimeSpan.Zero));

        var from = await SearchAsync(client, "?q=Datumtest&from=2026-04-01");
        var to = await SearchAsync(client, "?q=Datumtest&to=2026-04-01");

        Assert.Equal(["Datumtest maj"], Items(from).Select(item => Text(item, "location")));
        Assert.Equal(["Datumtest mars"], Items(to).Select(item => Text(item, "location")));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_answer_has_the_fields_of_ProblemDto_and_no_user_ids_or_email_addresses()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await client.GetAsync("/api/archive?pageSize=1", TestContext.Current.CancellationToken);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("@", body);
        var item = Items(JsonNode.Parse(body)!.AsObject())[0];
        Assert.Equal(
            ["assigneeName", "canEdit", "category", "closedAt", "closedByName", "closingNote", "createdAt",
                "createdByName", "description", "id", "isFlagged", "location", "reportedDeparture",
                "resolvedDeparture", "severity", "status", "unitId", "unitName", "unitType"],
            item.Select(field => field.Key).Order(StringComparer.Ordinal));
        // The route manager only reads, so nothing in the archive can be edited (AK-3.2.2).
        Assert.False(item["canEdit"]!.GetValue<bool>());
        Assert.False(item["isFlagged"]!.GetValue<bool>());
    }

    // A High problem that was open too long is flagged in the list of open problems. Once it is closed it is in the
    // archive, where nothing can be changed and nothing is flagged.
    [Fact]
    [Trait("Krav", "AK-3.2.2")]
    public async Task A_closed_High_problem_is_neither_flagged_nor_editable()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        await AddClosedAsync(
            api, Nordvind, "Hög och gammal", api.Time.GetUtcNow().AddDays(-20), "Klart", ProblemSeverity.High);

        var page = await SearchAsync(client, "?q=Hög%20och%20gammal");

        var item = Assert.Single(Items(page));
        Assert.Equal("High", Text(item, "severity"));
        Assert.False(item["isFlagged"]!.GetValue<bool>());
        Assert.False(item["canEdit"]!.GetValue<bool>());
    }

    [Theory]
    [InlineData(SeedAccounts.MalinLind)]
    [InlineData(SeedAccounts.PatrikHolm)]
    [InlineData(SeedAccounts.HenrikBerg)]
    [InlineData(SeedAccounts.KarinSjo)]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Staff_and_shift_leaders_get_403_and_no_problems(string email)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);

        var response = await client.GetAsync("/api/archive", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("Hytt", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Abuse", "MB-3.1")]
    public async Task Without_a_token_the_answer_is_401_and_no_problems()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await api.CreateClient().GetAsync("/api/archive", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("Hytt", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Abuse", "MB-4.2")]
    public async Task A_staff_token_with_the_role_changed_to_route_manager_gives_401_and_no_problems()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", TokenTampering.WithRole(token, Roles.RouteManager));

        var response = await client.GetAsync("/api/archive", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("Hytt", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("?category=Cabin,Cleaning", "category")]
    [InlineData("?category=99", "category")]
    [InlineData("?category=Nonsense", "category")]
    [InlineData("?category=cabin", "category")]
    [InlineData("?status=Open", "status")]
    [InlineData("?status=Fixed,CannotBeFixedOnboard", "status")]
    [InlineData("?status=Closed", "status")]
    [InlineData("?status=1", "status")]
    [InlineData("?shipId=abc", "shipId")]
    [InlineData("?shipId=0", "shipId")]
    [InlineData("?terminalId=-1", "terminalId")]
    [InlineData("?shipId=1&terminalId=1", "terminalId")]
    [InlineData("?from=2026-13-45", "from")]
    [InlineData("?from=igår", "from")]
    [InlineData("?from=2026-12-02&to=2026-12-01", "to")]
    [InlineData("?page=0", "page")]
    [InlineData("?page=abc", "page")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?pageSize=51", "pageSize")]
    [InlineData("?q=%00", "q")]
    [InlineData("?q=hytt%001", "q")]
    [InlineData("?q=%1F", "q")]
    [Trait("Krav", "AK-3.2.1")]
    public async Task An_invalid_filter_gives_400_with_the_field(string query, string field)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var response = await client.GetAsync("/api/archive" + query, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!
            ["errors"]!.AsObject();
        Assert.Contains(field, errors.Select(error => error.Key), StringComparer.OrdinalIgnoreCase);
    }

    // The archive is read-only: the route has no other method than GET, so nothing can edit, delete or reopen.
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    [Trait("Krav", "AK-3.2.2")]
    public async Task The_archive_route_answers_405_to_every_method_that_writes(string method)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var problemId = await api.ProblemIdAsync(Nordvind, ProblemStatus.Fixed);

        var onTheList = await client.SendAsync(new(new(method), "/api/archive"), TestContext.Current.CancellationToken);
        var onOne = await client.SendAsync(
            new(new(method), $"/api/archive/{problemId}"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, onTheList.StatusCode);
        Assert.Contains(onOne.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
    }

    // AK-3.2.2: every endpoint that writes a problem refuses the route manager, also those that are added later. The
    // policy runs before the body is read, so the request needs no body.
    [Fact]
    [Trait("Krav", "AK-3.2.2")]
    public async Task Every_endpoint_that_writes_problems_gives_the_route_manager_403()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);

        var writes = api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("api/problems", StringComparison.Ordinal))
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [])
                .Where(method => method != "GET")
                .Select(method => (Method: method, Url: "/" + RouteParameter().Replace(
                    endpoint.RoutePattern.RawText!, Guid.NewGuid().ToString()))))
            .ToList();
        Assert.NotEmpty(writes);

        foreach (var (method, url) in writes)
        {
            var response = await client.SendAsync(new(new(method), url), TestContext.Current.CancellationToken);

            Assert.True(
                response.StatusCode == HttpStatusCode.Forbidden,
                $"{method} {url} gave {(int)response.StatusCode}, not 403.");
        }
    }

    [Fact]
    [Trait("Krav", "AK-3.2.2")]
    public async Task Logging_a_problem_as_route_manager_gives_403_and_saves_nothing()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var before = await api.CountProblemsAsync();

        var response = await client.PostAsJsonAsync(
            "/api/problems",
            new { category = "Cabin", location = "Hytt 1", severity = "Low", description = "Test" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();

    private static async Task<JsonObject> SearchAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync("/api/archive" + query, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken))!;
    }

    private static List<JsonObject> Items(JsonObject page) =>
        [.. page["items"]!.AsArray().Select(item => item!.AsObject())];

    private static string? Text(JsonNode? node, string field) => node?[field]?.GetValue<string>();

    private static Task AddClosedAtAsync(ApiFactory api, string location, DateTimeOffset closedAt) =>
        AddClosedAsync(api, Nordvind, location, closedAt.AddHours(-2), "Klart");

    // A closed cabin problem on the ship. It was closed two hours after it was created, by Henrik Berg.
    private static Task AddClosedAsync(
        ApiFactory api,
        string shipName,
        string location,
        DateTimeOffset createdAt,
        string closingNote,
        ProblemSeverity severity = ProblemSeverity.Low) =>
        api.QueryDatabaseAsync(async db =>
        {
            var ship = await db.Ships.SingleAsync(s => s.Name == shipName, TestContext.Current.CancellationToken);
            var departureId = await db.Departures
                .Where(d => d.ShipId == ship.Id)
                .Select(d => d.Id)
                .FirstAsync(TestContext.Current.CancellationToken);
            var userId = await db.Users
                .Where(u => u.Email == SeedAccounts.MalinLind)
                .Select(u => u.Id)
                .SingleAsync(TestContext.Current.CancellationToken);
            var closedById = await db.Users
                .Where(u => u.Email == SeedAccounts.HenrikBerg)
                .Select(u => u.Id)
                .SingleAsync(TestContext.Current.CancellationToken);
            db.Problems.Add(new Problem
            {
                ShipId = ship.Id,
                ReportedDepartureId = departureId,
                Category = ProblemCategory.Cabin,
                Location = location,
                Severity = severity,
                Description = "Testproblem",
                Status = ProblemStatus.Fixed,
                ClosingNote = closingNote,
                CreatedById = userId,
                CreatedAt = createdAt,
                ClosedById = closedById,
                ClosedAt = createdAt.AddHours(2),
            });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return 0;
        });
}
