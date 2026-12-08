using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Controllers;

[Collection(DatabaseCollection.Name)]
public class ProblemsControllerTests(PostgresFixture postgres)
{
    private const string Nordvind = "M/S Nordvind";
    private const string Sydvind = "M/S Sydvind";
    private const string Gothenburg = "Terminal Göteborg";
    private const string Frederikshavn = "Terminal Frederikshavn";

    // At ApiFactory.StartTime, 09:00 in Stockholm, M/S Nordvind is on the crossing that left Göteborg at 07:30 and
    // arrives at 10:45. It is the seed's name for the current departure AVG-101 in AK-1.1.1.
    private const string NordvindCurrentDeparture = "AVG-261116-N1";

    private const string ValidJson =
        """{ "category": "Cabin", "location": "Hytt 412", "severity": "Medium", "description": "Trasig läslampa" }""";

    // ProblemDto in this story. isFlagged and canEdit come with their rules in US-2.3 and US-1.3.
    private static readonly string[] ProblemFields =
    [
        "assigneeName", "category", "closedAt", "closedByName", "closingNote", "createdAt", "createdByName",
        "description", "id", "location", "reportedDeparture", "resolvedDeparture", "severity", "status", "unitId",
        "unitName", "unitType",
    ];

    [Theory]
    [Trait("Krav", "AK-1.1.1")]
    [InlineData(SeedAccounts.MalinLind, "Malin Lind")]
    [InlineData(SeedAccounts.HenrikBerg, "Henrik Berg")]
    public async Task Staff_and_shift_leaders_on_a_ship_log_a_problem_on_its_current_departure(
        string email, string name)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);

        var response = await PostAsync(client, ValidJson);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadBodyAsync(response);
        var id = body["id"]!.GetValue<Guid>();
        Assert.Equal($"/api/problems/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(ProblemFields.Order(), body.Select(field => field.Key).Order());
        Assert.Equal(
            ("Ship", Nordvind, NordvindCurrentDeparture, name, "Open", api.Time.GetUtcNow()),
            (Text(body, "unitType"), Text(body, "unitName"), Text(body["reportedDeparture"], "code"),
                Text(body, "createdByName"), Text(body, "status"), body["createdAt"]!.GetValue<DateTimeOffset>()));

        var problem = await api.QueryDatabaseAsync(db => db.Problems
            .Include(p => p.Ship)
            .Include(p => p.ReportedDeparture)
            .Include(p => p.CreatedBy)
            .SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (Nordvind, null, NordvindCurrentDeparture, email),
            (problem.Ship?.Name, problem.TerminalId, problem.ReportedDeparture?.Code, problem.CreatedBy.Email));
        Assert.Equal(
            (ProblemCategory.Cabin, "Hytt 412", ProblemSeverity.Medium, "Trasig läslampa", ProblemStatus.Open),
            (problem.Category, problem.Location, problem.Severity, problem.Description, problem.Status));

        // Saved in UTC at the API's time. The frontend shows it in Europe/Stockholm.
        Assert.Equal(api.Time.GetUtcNow(), problem.CreatedAt);
        Assert.Equal(TimeSpan.Zero, problem.CreatedAt.Offset);
    }

    // The current departure is the ship's first departure that has not arrived. The 07:30 crossing arrives at 10:45,
    // and from then on the 12:00 crossing is current, also while the ship is in port.
    [Theory]
    [Trait("Krav", "AK-1.1.1")]
    [InlineData("10:44:59", "AVG-261116-N1")]
    [InlineData("10:45:00", "AVG-261116-N2")]
    public async Task A_problem_on_a_ship_gets_the_departure_that_has_not_arrived(string stockholmTime, string code)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        api.StartServer();
        api.Time.Advance(TimeOnly.Parse(stockholmTime, CultureInfo.InvariantCulture) - new TimeOnly(9, 0));
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await PostAsync(client, ValidJson);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(code, Text((await ReadBodyAsync(response))["reportedDeparture"], "code"));
    }

    [Theory]
    [Trait("Krav", "AK-1.1.2")]
    [InlineData(SeedAccounts.PatrikHolm)]
    [InlineData(SeedAccounts.KarinSjo)]
    public async Task Staff_and_shift_leaders_in_a_terminal_log_a_problem_without_a_departure(string email)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);

        var response = await PostAsync(client, ValidJson);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal(("Terminal", Gothenburg), (Text(body, "unitType"), Text(body, "unitName")));
        Assert.Null(body["reportedDeparture"]);
        var id = body["id"]!.GetValue<Guid>();
        var problem = await api.QueryDatabaseAsync(db => db.Problems
            .Include(p => p.Terminal)
            .SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal((Gothenburg, null, null), (problem.Terminal?.Name, problem.ShipId, problem.ReportedDepartureId));
    }

    [Fact]
    [Trait("Krav", "AK-1.1.3")]
    public async Task A_complaint_from_a_passenger_is_logged_as_an_ordinary_problem()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await PostAsync(client, """
            { "category": "Other", "location": "Café däck 7", "severity": "Low",
              "description": "Passagerare påpekar att mjölken är slut" }
            """);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await ReadBodyAsync(response))["id"]!.GetValue<Guid>();
        var problem = await api.QueryDatabaseAsync(db => db.Problems
            .Include(p => p.Ship)
            .SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (ProblemCategory.Other, "Café däck 7", ProblemSeverity.Low, "Passagerare påpekar att mjölken är slut",
                ProblemStatus.Open, Nordvind),
            (problem.Category, problem.Location, problem.Severity, problem.Description, problem.Status,
                problem.Ship?.Name));
    }

    // A null value means that the field is left out of the JSON.
    [Theory]
    [Trait("Krav", "AK-1.1.4")]
    [InlineData("category", null)]
    [InlineData("category", "null")]
    [InlineData("location", null)]
    [InlineData("location", "\"\"")]
    [InlineData("location", "\"   \"")]
    [InlineData("severity", null)]
    [InlineData("description", null)]
    [InlineData("description", "\" \\t\\n \"")]
    public async Task A_problem_without_a_required_field_gives_400_with_the_field_and_is_not_saved(
        string field, string? value)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var before = await api.CountProblemsAsync();

        var response = await PostAsync(client, ValidJsonWith(field, value));

        await AssertBadRequestForAsync(response, field);
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    [Fact]
    [Trait("Krav", "AK-1.1.4")]
    public async Task An_empty_problem_gives_400_with_all_four_fields()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await PostAsync(client, "{}");

        await AssertBadRequestForAsync(response, "category", "location", "severity", "description");
    }

    // An enum is sent as one of its names. A list like "Medium, High" would otherwise be read as flags and could
    // become another value of the enum (#37).
    [Theory]
    [InlineData("severity", "\"Medium, High\"")]
    [InlineData("severity", "2")]
    [InlineData("severity", "\"Huge\"")]
    [InlineData("category", "\"Cabin, Other\"")]
    [InlineData("category", "\"Cleaning, RestaurantAndShop\"")]
    [InlineData("category", "0")]
    [InlineData("category", "\"Hytt\"")]
    public async Task A_category_or_severity_that_is_not_one_of_its_names_gives_400(string field, string value)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var before = await api.CountProblemsAsync();

        var response = await PostAsync(client, ValidJsonWith(field, value));

        await AssertBadRequestForAsync(response, field);
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    // The form has no category for safety, and neither has the API (30 nov 9).
    [Theory]
    [Trait("Krav", "AK-1.1.5")]
    [InlineData("\"Safety\"")]
    [InlineData("\"Säkerhet\"")]
    public async Task There_is_no_category_for_safety(string value)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await PostAsync(client, ValidJsonWith("category", value));

        await AssertBadRequestForAsync(response, "category");
    }

    [Theory]
    [InlineData("location", 101)]
    [InlineData("description", 501)]
    public async Task A_location_over_100_or_a_description_over_500_characters_gives_400(string field, int length)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await PostAsync(client, ValidJsonWith(field, JsonString(new string('a', length))));

        await AssertBadRequestForAsync(response, field);
    }

    // Text is trimmed before it is checked and saved, so the spaces around it neither count nor stay.
    [Fact]
    public async Task Location_and_description_are_checked_and_saved_without_the_spaces_around_them()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var location = new string('L', 100);
        var description = new string('B', 500);
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["location"] = $"  {location} ";
        json["description"] = $"\n{description}  ";

        var response = await PostAsync(client, json.ToJsonString());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await ReadBodyAsync(response))["id"]!.GetValue<Guid>();
        var problem = await api.QueryDatabaseAsync(db =>
            db.Problems.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal((location, description), (problem.Location, problem.Description));
    }

    [Fact]
    public async Task Broken_json_gives_400_without_a_stack_trace()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await PostAsync(client, """{ "category": "Cabin", "location": """);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        // A stack frame looks like "at Servicelogg.Api.Controllers.ProblemsController.Create(". The message from the
        // JSON reader says "at the end of the JSON payload", so " at " alone is not enough.
        Assert.DoesNotMatch(@"at [\w.`<>]+\(", body);
        Assert.DoesNotContain("Exception", body);
    }

    [Fact]
    public async Task A_body_that_is_not_json_gives_415_as_problem_details()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        var response = await client.PostAsync(
            "/api/problems",
            new StringContent(ValidJson, Encoding.UTF8, "text/plain"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // Kestrel's limit on the body applies only in a real server, so this test runs the API in Kestrel, on a free port
    // so that two test runs at the same time do not collide.
    [Fact]
    public async Task A_body_over_1_MB_gives_413_as_problem_details_and_nothing_is_saved()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        api.UseKestrel(0);
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var before = await api.CountProblemsAsync();

        var response = await PostAsync(client, ValidJsonWith("description", JsonString(new string('a', 1024 * 1024))));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    // The seed has departures 90 days ahead. After them a ship has no current departure, but a terminal needs none.
    [Theory]
    [InlineData(SeedAccounts.MalinLind, HttpStatusCode.Conflict)]
    [InlineData(SeedAccounts.PatrikHolm, HttpStatusCode.Created)]
    public async Task Without_a_current_departure_a_ship_gets_409_but_a_terminal_logs_the_problem(
        string email, HttpStatusCode expected)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        api.StartServer();
        api.Time.Advance(TimeSpan.FromDays(DepartureSchedule.DaysAhead + 1));
        var client = await api.LoggedInAs(email);
        var before = await api.CountProblemsAsync();

        var response = await PostAsync(client, ValidJson);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Conflict)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(before, await api.CountProblemsAsync());
        }
    }

    // The role is checked before the body, so the route manager gets 403 also for a body that is not valid.
    [Theory]
    [Trait("Krav", "AK-1.1.6")]
    [InlineData(ValidJson)]
    [InlineData("{}")]
    public async Task The_route_manager_gets_403_and_nothing_is_saved(string json)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var before = await api.CountProblemsAsync();

        var response = await PostAsync(client, json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(before, await api.CountProblemsAsync());
    }

    [Fact]
    [Trait("Abuse", "MB-2.3")]
    public async Task Fields_that_the_client_may_not_set_are_ignored_and_the_role_is_not_raised()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var sydvind = await api.ShipIdAsync(Sydvind);
        var gothenburg = await api.TerminalIdAsync(Gothenburg);
        var evaNyman = await UserIdAsync(api, SeedAccounts.EvaNyman);
        var sentId = Guid.NewGuid();
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json["role"] = Roles.ShiftLeader;
        json["status"] = "Closed";
        json["id"] = sentId;
        json["shipId"] = sydvind;
        json["terminalId"] = gothenburg;
        json["unitType"] = "Terminal";
        json["unitId"] = gothenburg;
        json["reportedDepartureId"] = 1;
        json["createdById"] = evaNyman;
        json["createdAt"] = "2020-01-01T00:00:00Z";
        json["closedById"] = evaNyman;
        json["closedAt"] = "2020-01-02T00:00:00Z";
        json["closingNote"] = "Stängt";

        var response = await PostAsync(client, json.ToJsonString());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await ReadBodyAsync(response))["id"]!.GetValue<Guid>();
        Assert.NotEqual(sentId, id);
        var problem = await api.QueryDatabaseAsync(db => db.Problems
            .Include(p => p.Ship)
            .Include(p => p.ReportedDeparture)
            .Include(p => p.CreatedBy)
            .SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (ProblemStatus.Open, Nordvind, null, NordvindCurrentDeparture, SeedAccounts.MalinLind,
                api.Time.GetUtcNow()),
            (problem.Status, problem.Ship?.Name, problem.TerminalId, problem.ReportedDeparture?.Code,
                problem.CreatedBy.Email, problem.CreatedAt));
        Assert.Equal((null, null, null), (problem.ClosedById, problem.ClosedAt, problem.ClosingNote));
        Assert.Equal(Roles.Staff, Assert.Single(await RolesOfAsync(api, SeedAccounts.MalinLind)));
    }

    // The unit comes from the token (#42). A unit in the query or a header changes nothing.
    [Fact]
    public async Task A_unit_in_the_query_or_a_header_does_not_move_a_new_problem()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        var sydvind = await api.ShipIdAsync(Sydvind);
        using var request = WithOtherUnit(
            new HttpRequestMessage(HttpMethod.Post, $"/api/problems?shipId={sydvind}&unit_id={sydvind}")
            {
                Content = new StringContent(ValidJson, Encoding.UTF8, "application/json"),
            },
            sydvind);

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(Nordvind, Text(await ReadBodyAsync(response), "unitName"));
    }

    [Theory]
    [InlineData(SeedAccounts.MalinLind, Nordvind)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    public async Task Staff_and_shift_leaders_read_an_open_problem_on_their_own_unit(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Open);

        var response = await GetAsync(client, id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        var problem = await api.QueryDatabaseAsync(db =>
            db.Problems.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        Assert.Equal(
            (id, unit, problem.Location, problem.Description, "Open"),
            (body["id"]!.GetValue<Guid>(), Text(body, "unitName"), Text(body, "location"), Text(body, "description"),
                Text(body, "status")));
    }

    [Theory]
    [InlineData(Sydvind, ProblemStatus.Open)]
    [InlineData(Frederikshavn, ProblemStatus.Open)]
    [InlineData(Nordvind, ProblemStatus.Fixed)]
    [InlineData(Gothenburg, ProblemStatus.Fixed)]
    public async Task The_route_manager_reads_any_problem_on_the_route_also_a_closed_one(
        string unit, ProblemStatus status)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.EvaNyman);
        var id = await api.ProblemIdAsync(unit, status);

        var response = await GetAsync(client, id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal((unit, status.ToString()), (Text(body, "unitName"), Text(body, "status")));
        if (status != ProblemStatus.Open)
        {
            Assert.NotNull(Text(body, "closingNote"));
            Assert.NotNull(Text(body, "closedByName"));
            Assert.NotNull(body["closedAt"]);
        }
    }

    // The answer is the same as for a problem that does not exist, so it does not tell that the problem is there.
    [Theory]
    [Trait("Abuse", "MB-1.1")]
    [InlineData(SeedAccounts.MalinLind, Nordvind, Sydvind)]
    [InlineData(SeedAccounts.MalinLind, Nordvind, Gothenburg)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind, Sydvind)]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg, Frederikshavn)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg, Nordvind)]
    public async Task A_problem_on_another_unit_gives_the_same_404_as_one_that_does_not_exist(
        string email, string ownUnit, string otherUnit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        await AssertReadsAsync(client, await api.ProblemIdAsync(ownUnit, ProblemStatus.Open));
        var id = await api.ProblemIdAsync(otherUnit, ProblemStatus.Open);

        var response = await GetAsync(client, id);

        await AssertSameNotFoundAsUnknownAsync(client, response);
    }

    // Ships and terminals have ids of their own, so a ship and a terminal can have the same id. unit_type in the token
    // decides which of them unit_id means.
    [Theory]
    [Trait("Abuse", "MB-1.1")]
    [InlineData(SeedAccounts.MalinLind, UnitType.Ship)]
    [InlineData(SeedAccounts.PatrikHolm, UnitType.Terminal)]
    public async Task A_problem_on_the_other_kind_of_unit_with_the_same_id_gives_404(string email, UnitType unitType)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        var user = await api.QueryDatabaseAsync(db =>
            db.Users.SingleAsync(u => u.Email == email, TestContext.Current.CancellationToken));
        var unitId = unitType == UnitType.Ship ? user.ShipId : user.TerminalId;
        var onOwnUnit = await OpenProblemIdAsync(api, unitType, unitId);
        await AssertReadsAsync(client, onOwnUnit);
        var otherType = unitType == UnitType.Ship ? UnitType.Terminal : UnitType.Ship;
        var id = await OpenProblemIdAsync(api, otherType, unitId);

        var response = await GetAsync(client, id);

        await AssertSameNotFoundAsUnknownAsync(client, response);
    }

    // Staff and shift leaders see only the open problems on their unit. The archive is the route manager's.
    [Theory]
    [InlineData(SeedAccounts.MalinLind, Nordvind)]
    [InlineData(SeedAccounts.HenrikBerg, Nordvind)]
    [InlineData(SeedAccounts.PatrikHolm, Gothenburg)]
    [InlineData(SeedAccounts.KarinSjo, Gothenburg)]
    public async Task A_closed_problem_on_the_own_unit_gives_404_to_staff_and_shift_leaders(string email, string unit)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        await AssertReadsAsync(client, await api.ProblemIdAsync(unit, ProblemStatus.Open));
        var id = await api.ProblemIdAsync(unit, ProblemStatus.Fixed);

        var response = await GetAsync(client, id);

        await AssertSameNotFoundAsUnknownAsync(client, response);
    }

    [Theory]
    [InlineData(SeedAccounts.MalinLind, Nordvind, "6f1c2b0e-3d4a-4f5b-8c6d-7e8f9a0b1c2d")]
    [InlineData(SeedAccounts.MalinLind, Nordvind, "abc")]
    [InlineData(SeedAccounts.MalinLind, Nordvind, "42")]
    [InlineData(SeedAccounts.EvaNyman, Sydvind, "6f1c2b0e-3d4a-4f5b-8c6d-7e8f9a0b1c2d")]
    [InlineData(SeedAccounts.EvaNyman, Sydvind, "abc")]
    public async Task An_id_that_does_not_exist_or_is_not_a_guid_gives_404(string email, string readable, string id)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(email);
        await AssertReadsAsync(client, await api.ProblemIdAsync(readable, ProblemStatus.Open));

        var response = await client.GetAsync($"/api/problems/{id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // The unit comes from the token (#42). A unit in the query or a header does not open another unit's problem.
    [Fact]
    public async Task A_unit_in_the_query_or_a_header_does_not_open_another_units_problem()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);
        await AssertReadsAsync(client, await api.ProblemIdAsync(Nordvind, ProblemStatus.Open));
        var sydvind = await api.ShipIdAsync(Sydvind);
        var id = await api.ProblemIdAsync(Sydvind, ProblemStatus.Open);
        using var request = WithOtherUnit(
            new HttpRequestMessage(HttpMethod.Get, $"/api/problems/{id}?shipId={sydvind}&unit_id={sydvind}"), sydvind);

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HttpRequestMessage WithOtherUnit(HttpRequestMessage request, int shipId)
    {
        request.Headers.Add("X-Ship-Id", shipId.ToString(CultureInfo.InvariantCulture));
        request.Headers.Add("unit_type", "Ship");
        request.Headers.Add("unit_id", shipId.ToString(CultureInfo.InvariantCulture));
        return request;
    }

    // A control before a test of 404: the user reads a problem that the user may see, so a 404 after it comes from
    // what the user may see and not from a route that is missing.
    private static async Task AssertReadsAsync(HttpClient client, Guid id) =>
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(client, id)).StatusCode);

    private static Task<Guid> OpenProblemIdAsync(ApiFactory api, UnitType unitType, int? unitId) =>
        api.QueryDatabaseAsync(db => db.Problems
            .Where(p => p.Status == ProblemStatus.Open)
            .Where(p => unitType == UnitType.Ship ? p.ShipId == unitId : p.TerminalId == unitId)
            .Select(p => p.Id)
            .FirstAsync(TestContext.Current.CancellationToken));

    private static async Task AssertSameNotFoundAsUnknownAsync(HttpClient client, HttpResponseMessage response)
    {
        var unknown = await GetAsync(client, Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(await WithoutTraceIdAsync(unknown), await WithoutTraceIdAsync(response));
    }

    private static async Task<string> WithoutTraceIdAsync(HttpResponseMessage response)
    {
        var body = await ReadBodyAsync(response);
        body.Remove("traceId");
        return $"{response.Content.Headers.ContentType?.MediaType} {body.ToJsonString()}";
    }

    private static async Task AssertBadRequestForAsync(HttpResponseMessage response, params string[] fields)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await ReadBodyAsync(response))["errors"]!.AsObject()
            .Select(error => error.Key.Replace("$.", "", StringComparison.Ordinal));
        foreach (var field in fields)
        {
            Assert.Contains(field, errors, StringComparer.OrdinalIgnoreCase);
        }
    }

    // The valid problem with the field set to the JSON value, or without the field when the value is null.
    private static string ValidJsonWith(string field, string? jsonValue)
    {
        var json = JsonNode.Parse(ValidJson)!.AsObject();
        json.Remove(field);
        if (jsonValue is not null)
        {
            json[field] = JsonNode.Parse(jsonValue);
        }

        return json.ToJsonString();
    }

    private static string JsonString(string text) => JsonValue.Create(text).ToJsonString();

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string json) =>
        client.PostAsync(
            "/api/problems",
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

    private static Task<List<string?>> RolesOfAsync(ApiFactory api, string email) =>
        api.QueryDatabaseAsync(db => db.UserRoles
            .Where(userRole => db.Users.Any(u => u.Id == userRole.UserId && u.Email == email))
            .Join(db.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name)
            .ToListAsync(TestContext.Current.CancellationToken));
}
