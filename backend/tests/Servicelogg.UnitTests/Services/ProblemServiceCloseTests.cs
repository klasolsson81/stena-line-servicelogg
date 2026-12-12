using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

// A shift leader closes an open problem on the unit (US-2.1). The ShiftLeader policy keeps everyone else out before
// the service is called, so that is tested in the integration tests.
public class ProblemServiceCloseTests
{
    private const int ShipId = 1;
    private const int TerminalId = 1;
    private const int ReportedDepartureId = 101;
    private const int CurrentDepartureId = 102;

    private static readonly CloseProblemRequest Fixed = new()
    {
        Status = ProblemStatus.Fixed,
        ClosingNote = "Bytt trasig säkring",
    };

    private static readonly CurrentUser Henrik = new("henrik", Roles.ShiftLeader, new Unit(UnitType.Ship, ShipId));
    private static readonly CurrentUser Karin =
        new("karin", Roles.ShiftLeader, new Unit(UnitType.Terminal, TerminalId));

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 7, 0, 0, TimeSpan.Zero));
    private readonly FakeProblemRepository problems = new();
    private readonly FakeDepartureRepository departures = new();

    public ProblemServiceCloseTests() => departures.CurrentByShip[ShipId] = CurrentDepartureId;

    // The problem was reported on an earlier departure, and is resolved on the one that is current now.
    [Fact]
    [Trait("Krav", "AK-2.1.1")]
    public async Task The_shift_leader_closes_the_problem_on_the_current_departure()
    {
        var problem = OnShip();
        time.Advance(TimeSpan.FromHours(2));

        var result = await Service().CloseAsync(Henrik, problem.Id, Fixed, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Done, result.Outcome);
        Assert.Equal(
            (ProblemStatus.Fixed, "Bytt trasig säkring", "henrik", time.GetUtcNow(), CurrentDepartureId),
            (problem.Status, problem.ClosingNote, problem.ClosedById, problem.ClosedAt, problem.ResolvedDepartureId));
        Assert.Equal(time.GetUtcNow(), departures.AskedAt);
    }

    // The answer is the closed problem, with who closed it and on which departure. Nobody may change it any more.
    [Fact]
    [Trait("Krav", "AK-2.1.1")]
    public async Task The_answer_is_the_closed_problem()
    {
        var problem = OnShip();

        var result = await Service().CloseAsync(Henrik, problem.Id, Fixed, TestContext.Current.CancellationToken);

        var dto = result.Problem;
        Assert.Equal(
            (problem.Id, ProblemStatus.Fixed, "Bytt trasig säkring", "Namn på henrik", time.GetUtcNow(),
                CurrentDepartureId, false),
            (dto?.Id, dto?.Status, dto?.ClosingNote, dto?.ClosedByName, dto?.ClosedAt, dto?.ResolvedDeparture?.Id,
                dto?.CanEdit));
    }

    [Fact]
    [Trait("Krav", "AK-2.1.2")]
    public async Task The_shift_leader_in_a_terminal_closes_with_the_same_status_and_without_a_departure()
    {
        var problem = InTerminal();
        var request = new CloseProblemRequest
        {
            Status = ProblemStatus.CannotBeFixedOnboard,
            ClosingNote = "Kräver extern elektriker",
        };

        var result = await Service().CloseAsync(Karin, problem.Id, request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Done, result.Outcome);
        Assert.Equal(
            (ProblemStatus.CannotBeFixedOnboard, "Kräver extern elektriker", "karin", (int?)null),
            (problem.Status, problem.ClosingNote, problem.ClosedById, problem.ResolvedDepartureId));
        Assert.Null(departures.AskedAt);
    }

    // As when a problem is logged: the closing departure would be unknown (docs/06).
    [Fact]
    public async Task Without_a_current_departure_the_problem_stays_open()
    {
        var problem = OnShip();
        departures.CurrentByShip.Remove(ShipId);

        var result = await Service().CloseAsync(Henrik, problem.Id, Fixed, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Conflict, result.Outcome);
        AssertOpen(problem);
    }

    [Fact]
    [Trait("Abuse", "MB-1.2")]
    public async Task A_problem_on_another_unit_is_not_found_and_stays_open()
    {
        var onOtherShip = OnShip(shipId: 2);
        var onShip = OnShip();

        var ship = await Service().CloseAsync(Henrik, onOtherShip.Id, Fixed, TestContext.Current.CancellationToken);
        var terminal = await Service().CloseAsync(Karin, onShip.Id, Fixed, TestContext.Current.CancellationToken);

        Assert.Equal((ProblemOutcome.NotFound, ProblemOutcome.NotFound), (ship.Outcome, terminal.Outcome));
        AssertOpen(onOtherShip);
        AssertOpen(onShip);
    }

    [Fact]
    public async Task A_closed_problem_is_not_found_and_stays_as_it_was_closed()
    {
        var problem = OnShip();
        problem.Status = ProblemStatus.Fixed;
        problem.ClosingNote = "Bytt trasig säkring";
        problem.ClosedById = "anders";
        problem.ClosedAt = time.GetUtcNow();
        problem.ResolvedDepartureId = ReportedDepartureId;
        time.Advance(TimeSpan.FromHours(1));
        var again = new CloseProblemRequest { Status = ProblemStatus.CannotBeFixedOnboard, ClosingNote = "Igen" };

        var result = await Service().CloseAsync(Henrik, problem.Id, again, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.NotFound, result.Outcome);
        Assert.Equal(
            (ProblemStatus.Fixed, "Bytt trasig säkring", "anders", ReportedDepartureId),
            (problem.Status, problem.ClosingNote, problem.ClosedById, problem.ResolvedDepartureId));
    }

    // Someone else closed the problem after it was read, so there is no open problem to close.
    [Fact]
    public async Task A_problem_that_was_closed_after_it_was_read_is_not_found()
    {
        var problem = OnShip();
        problems.ClosedBeforeSave = true;

        var result = await Service().CloseAsync(Henrik, problem.Id, Fixed, TestContext.Current.CancellationToken);

        Assert.Equal((ProblemOutcome.NotFound, null), (result.Outcome, result.Problem));
    }

    [Fact]
    public async Task A_problem_that_does_not_exist_is_not_found()
    {
        var result = await Service().CloseAsync(Henrik, Guid.NewGuid(), Fixed, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.NotFound, result.Outcome);
    }

    private ProblemService Service() => new(problems, departures, new FakeUnitRepository(), time);

    private Problem OnShip(int shipId = ShipId) =>
        Saved(new Problem
        {
            ShipId = shipId,
            ReportedDepartureId = ReportedDepartureId,
            Location = "Hytt 412",
            Description = "Trasig läslampa",
            CreatedById = "malin",
        });

    private Problem InTerminal() =>
        Saved(new Problem
        {
            TerminalId = TerminalId,
            Location = "Hytt 412",
            Description = "Trasig läslampa",
            CreatedById = "patrik",
        });

    private Problem Saved(Problem problem)
    {
        problem.Id = Guid.NewGuid();
        problem.Category = ProblemCategory.Cabin;
        problem.Severity = ProblemSeverity.Medium;
        problem.Status = ProblemStatus.Open;
        problem.CreatedAt = time.GetUtcNow();
        problems.Saved.Add(problem);
        return problem;
    }

    private static void AssertOpen(Problem problem) =>
        Assert.Equal(
            (ProblemStatus.Open, null, null, null, null),
            (problem.Status, problem.ClosingNote, problem.ClosedById, problem.ClosedAt, problem.ResolvedDepartureId));
}
