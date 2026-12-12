using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

public class ProblemServiceTests
{
    private const int ShipId = 1;
    private const int TerminalId = 1;
    private const int CurrentDepartureId = 101;

    private static readonly CreateProblemRequest Request = new()
    {
        Category = ProblemCategory.Cabin,
        Location = "Hytt 412",
        Severity = ProblemSeverity.Medium,
        Description = "Trasig läslampa",
    };

    // 09:00 in Stockholm.
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly FakeProblemRepository problems = new();
    private readonly FakeDepartureRepository departures = new();

    [Fact]
    [Trait("Krav", "AK-1.1.1")]
    public async Task A_problem_on_a_ship_gets_the_ship_its_current_departure_the_creator_and_the_time()
    {
        departures.CurrentByShip[ShipId] = CurrentDepartureId;
        var user = new CurrentUser("malin", Roles.Staff, new Unit(UnitType.Ship, ShipId));

        var created = await Service().CreateAsync(user, Request, TestContext.Current.CancellationToken);

        var problem = Assert.Single(problems.Saved);
        Assert.Equal(
            (ShipId, null, CurrentDepartureId, "malin", time.GetUtcNow(), ProblemStatus.Open),
            (problem.ShipId, problem.TerminalId, problem.ReportedDepartureId, problem.CreatedById, problem.CreatedAt,
                problem.Status));
        Assert.Equal(
            (ProblemCategory.Cabin, "Hytt 412", ProblemSeverity.Medium, "Trasig läslampa"),
            (problem.Category, problem.Location, problem.Severity, problem.Description));
        Assert.Equal(time.GetUtcNow(), departures.AskedAt);
        Assert.Equal(problem.Id, created?.Id);
    }

    // The terminal has the same id as the ship, so a mix-up of the columns would show.
    [Fact]
    [Trait("Krav", "AK-1.1.2")]
    public async Task A_problem_in_a_terminal_gets_the_terminal_and_no_departure()
    {
        departures.CurrentByShip[ShipId] = CurrentDepartureId;
        var user = new CurrentUser("patrik", Roles.Staff, new Unit(UnitType.Terminal, TerminalId));

        var created = await Service().CreateAsync(user, Request, TestContext.Current.CancellationToken);

        var problem = Assert.Single(problems.Saved);
        Assert.Equal((null, TerminalId, null), (problem.ShipId, problem.TerminalId, problem.ReportedDepartureId));
        Assert.Null(departures.AskedAt);
        Assert.Equal(
            (UnitType.Terminal, TerminalId, null), (created?.UnitType, created?.UnitId, created?.ReportedDeparture));
    }

    [Fact]
    public async Task A_ship_without_a_current_departure_gets_null_and_nothing_is_saved()
    {
        var user = new CurrentUser("malin", Roles.Staff, new Unit(UnitType.Ship, ShipId));

        var created = await Service().CreateAsync(user, Request, TestContext.Current.CancellationToken);

        Assert.Null(created);
        Assert.Empty(problems.Saved);
    }

    [Fact]
    public async Task The_route_manager_reads_a_closed_problem_on_any_unit()
    {
        var closed = Saved(ProblemStatus.Fixed, shipId: 2);
        var user = new CurrentUser("eva", Roles.RouteManager, Unit: null);

        var problem = await Service().GetAsync(user, closed.Id, TestContext.Current.CancellationToken);

        Assert.Equal(closed.Id, problem?.Id);
    }

    [Fact]
    public async Task Staff_read_only_the_open_problems_on_their_own_unit()
    {
        var open = Saved(ProblemStatus.Open, shipId: ShipId);
        var closed = Saved(ProblemStatus.Fixed, shipId: ShipId);
        var otherShip = Saved(ProblemStatus.Open, shipId: 2);
        var terminalWithTheSameId = Saved(ProblemStatus.Open, terminalId: ShipId);
        var user = new CurrentUser("malin", Roles.Staff, new Unit(UnitType.Ship, ShipId));
        var service = Service();

        Assert.Equal(open.Id, (await service.GetAsync(user, open.Id, TestContext.Current.CancellationToken))?.Id);
        Assert.Null(await service.GetAsync(user, closed.Id, TestContext.Current.CancellationToken));
        Assert.Null(await service.GetAsync(user, otherShip.Id, TestContext.Current.CancellationToken));
        Assert.Null(await service.GetAsync(user, terminalWithTheSameId.Id, TestContext.Current.CancellationToken));
    }

    // Every staff token has a unit. If one does not, the user sees nothing rather than everything.
    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.ShiftLeader)]
    public async Task Staff_without_a_unit_read_nothing(string role)
    {
        var open = Saved(ProblemStatus.Open, shipId: ShipId);
        var user = new CurrentUser("ingen", role, Unit: null);

        var problem = await Service().GetAsync(user, open.Id, TestContext.Current.CancellationToken);

        Assert.Null(problem);
    }

    private ProblemService Service() => new(problems, departures, new FakeUnitRepository(), time);

    private Problem Saved(ProblemStatus status, int? shipId = null, int? terminalId = null)
    {
        var problem = new Problem
        {
            Id = Guid.NewGuid(),
            ShipId = shipId,
            TerminalId = terminalId,
            ReportedDepartureId = shipId is null ? null : CurrentDepartureId,
            Category = ProblemCategory.Cabin,
            Location = "Hytt 412",
            Severity = ProblemSeverity.Medium,
            Description = "Trasig läslampa",
            Status = status,
            CreatedById = "sara",
            CreatedAt = time.GetUtcNow(),
        };
        problems.Saved.Add(problem);
        return problem;
    }
}
