using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

// Who may correct a problem, and when (US-1.3): staff their own open problem during the shift, shift leaders every
// open problem on their unit.
public class ProblemServiceUpdateTests
{
    private const int ShipId = 1;
    private const int TerminalId = 1;
    private const int ReportedDepartureId = 101;
    private const int NextDepartureId = 102;

    private static readonly UpdateProblemRequest Request = new()
    {
        Category = ProblemCategory.TechnologyAndWifi,
        Location = "Hytt 414",
        Severity = ProblemSeverity.High,
        Description = "Ingen ström i hytten",
    };

    private static readonly CurrentUser Malin = new("malin", Roles.Staff, new Unit(UnitType.Ship, ShipId));
    private static readonly CurrentUser Sara = new("sara", Roles.Staff, new Unit(UnitType.Ship, ShipId));
    private static readonly CurrentUser Henrik = new("henrik", Roles.ShiftLeader, new Unit(UnitType.Ship, ShipId));
    private static readonly CurrentUser Patrik = new("patrik", Roles.Staff, new Unit(UnitType.Terminal, TerminalId));
    private static readonly CurrentUser Karin =
        new("karin", Roles.ShiftLeader, new Unit(UnitType.Terminal, TerminalId));
    private static readonly CurrentUser Eva = new("eva", Roles.RouteManager, Unit: null);

    // 08:00 in Stockholm, as in AK-1.3.2.
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 7, 0, 0, TimeSpan.Zero));
    private readonly FakeProblemRepository problems = new();
    private readonly FakeDepartureRepository departures = new();

    public ProblemServiceUpdateTests() => departures.CurrentByShip[ShipId] = ReportedDepartureId;

    [Fact]
    [Trait("Krav", "AK-1.3.1")]
    public async Task The_creator_corrects_the_problem_while_its_departure_is_current()
    {
        var problem = OnShip(createdBy: "malin");

        var result = await Service().UpdateAsync(Malin, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Done, result.Outcome);
        AssertUpdated(problem);
        Assert.Equal(
            (problem.Id, "Hytt 414", true), (result.Problem?.Id, result.Problem?.Location, result.Problem?.CanEdit));
        Assert.Equal(time.GetUtcNow(), departures.AskedAt);
    }

    // A shift leader closed the problem after it was read, so there is no open problem to save the change to.
    [Fact]
    public async Task A_change_to_a_problem_that_was_closed_after_it_was_read_is_not_found()
    {
        var problem = OnShip(createdBy: "malin");
        problems.ClosedBeforeSave = true;

        var result = await Service().UpdateAsync(Malin, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal((ProblemOutcome.NotFound, null), (result.Outcome, result.Problem));
    }

    [Fact]
    [Trait("Krav", "AK-1.3.3")]
    public async Task The_creator_may_not_correct_the_problem_when_the_next_departure_is_current()
    {
        var problem = OnShip(createdBy: "malin");
        departures.CurrentByShip[ShipId] = NextDepartureId;

        var result = await Service().UpdateAsync(Malin, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Forbidden, result.Outcome);
        AssertUnchanged(problem);
    }

    // 15:59:59 is within the eight hours from 08:00, and 16:00:00 is not.
    [Theory]
    [Trait("Krav", "AK-1.3.2")]
    [InlineData(-1, ProblemOutcome.Done)]
    [InlineData(0, ProblemOutcome.Forbidden)]
    public async Task The_creator_in_a_terminal_corrects_the_problem_for_eight_hours(
        int secondsFromEightHours, ProblemOutcome expected)
    {
        var problem = InTerminal(createdBy: "patrik");
        time.Advance(TimeSpan.FromHours(8) + TimeSpan.FromSeconds(secondsFromEightHours));

        var result = await Service().UpdateAsync(Patrik, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.Outcome);
        if (expected == ProblemOutcome.Done)
        {
            AssertUpdated(problem);
        }
        else
        {
            AssertUnchanged(problem);
        }
    }

    [Fact]
    [Trait("Krav", "AK-1.3.4")]
    public async Task Staff_may_not_correct_a_colleagues_problem_during_the_same_shift()
    {
        var problem = OnShip(createdBy: "malin");

        var result = await Service().UpdateAsync(Sara, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Forbidden, result.Outcome);
        AssertUnchanged(problem);
    }

    [Fact]
    [Trait("Krav", "AK-1.3.5")]
    public async Task A_shift_leader_changes_someone_elses_problem_from_an_earlier_departure()
    {
        var problem = OnShip(createdBy: "sara");
        departures.CurrentByShip[ShipId] = NextDepartureId;

        var result = await Service().UpdateAsync(Henrik, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Done, result.Outcome);
        AssertUpdated(problem);
    }

    [Fact]
    [Trait("Krav", "AK-1.3.5")]
    public async Task A_shift_leader_in_a_terminal_changes_someone_elses_problem_after_eight_hours()
    {
        var problem = InTerminal(createdBy: "patrik");
        time.Advance(TimeSpan.FromHours(9));

        var result = await Service().UpdateAsync(Karin, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.Done, result.Outcome);
        AssertUpdated(problem);
    }

    // The terminal has the same id as the ship, so a mix-up of the columns would show.
    [Theory]
    [Trait("Abuse", "MB-1.2")]
    [InlineData("ship")]
    [InlineData("terminal")]
    public async Task A_problem_on_another_unit_is_not_found_and_stays_unchanged(string unit)
    {
        var problem = unit == "ship" ? OnShip(createdBy: "anders", shipId: 2) : InTerminal(createdBy: "malin");

        var result = await Service().UpdateAsync(Henrik, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.NotFound, result.Outcome);
        AssertUnchanged(problem);
    }

    // A closed problem is in the archive, which only the route manager reads, so it cannot be changed or reopened.
    [Fact]
    public async Task A_closed_problem_is_not_found_and_stays_unchanged()
    {
        var problem = OnShip(createdBy: "malin");
        problem.Status = ProblemStatus.Fixed;

        var result = await Service().UpdateAsync(Henrik, problem.Id, Request, TestContext.Current.CancellationToken);

        Assert.Equal(ProblemOutcome.NotFound, result.Outcome);
        AssertUnchanged(problem);
    }

    // canEdit tells V-4 whether the form is read-only (AK-1.3.4). It follows the same rule as the update.
    [Theory]
    [Trait("Krav", "AK-1.3.4")]
    [InlineData("malin", ReportedDepartureId, true)]
    [InlineData("malin", NextDepartureId, false)]
    [InlineData("sara", ReportedDepartureId, false)]
    [InlineData("henrik", NextDepartureId, true)]
    [InlineData("eva", ReportedDepartureId, false)]
    public async Task A_read_problem_says_whether_the_user_may_change_it(
        string userId, int currentDepartureId, bool canEdit)
    {
        var problem = OnShip(createdBy: "malin");
        departures.CurrentByShip[ShipId] = currentDepartureId;
        CurrentUser[] users = [Malin, Sara, Henrik, Eva];

        var read = await Service().GetAsync(
            users.Single(u => u.Id == userId), problem.Id, TestContext.Current.CancellationToken);

        Assert.Equal(canEdit, read?.CanEdit);
    }

    [Fact]
    public async Task The_route_manager_may_not_change_a_closed_problem()
    {
        var problem = OnShip(createdBy: "malin");
        problem.Status = ProblemStatus.Fixed;

        var read = await Service().GetAsync(Eva, problem.Id, TestContext.Current.CancellationToken);

        Assert.False(read?.CanEdit);
    }

    private ProblemService Service() => new(problems, departures, new FakeUnitRepository(), time);

    private Problem OnShip(string createdBy, int shipId = ShipId) =>
        Saved(new Problem
        {
            ShipId = shipId,
            ReportedDepartureId = ReportedDepartureId,
            Location = "Hytt 412",
            Description = "Trasig läslampa",
            CreatedById = createdBy,
        });

    private Problem InTerminal(string createdBy) =>
        Saved(new Problem
        {
            TerminalId = TerminalId,
            Location = "Hytt 412",
            Description = "Trasig läslampa",
            CreatedById = createdBy,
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

    private static void AssertUpdated(Problem problem) =>
        Assert.Equal(
            (ProblemCategory.TechnologyAndWifi, "Hytt 414", ProblemSeverity.High, "Ingen ström i hytten",
                ProblemStatus.Open),
            (problem.Category, problem.Location, problem.Severity, problem.Description, problem.Status));

    private static void AssertUnchanged(Problem problem) =>
        Assert.Equal(
            (ProblemCategory.Cabin, "Hytt 412", ProblemSeverity.Medium, "Trasig läslampa"),
            (problem.Category, problem.Location, problem.Severity, problem.Description));
}
