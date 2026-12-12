using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

// isFlagged in a single problem (US-2.3): the same rule as in the list, for everyone who sees the problem, with the
// current departure of the problem's ship.
public class ProblemServiceFlagTests
{
    private const int ShipId = 1;
    private const int ReportedDepartureId = 101;
    private const int NextDepartureId = 102;
    private const int TerminalId = 2;

    private static readonly CurrentUser Malin = new("malin", Roles.Staff, new Unit(UnitType.Ship, ShipId));
    private static readonly CurrentUser Henrik = new("henrik", Roles.ShiftLeader, new Unit(UnitType.Ship, ShipId));
    private static readonly CurrentUser Eva = new("eva", Roles.RouteManager, Unit: null);
    private static readonly CurrentUser Patrik =
        new("patrik", Roles.Staff, new Unit(UnitType.Terminal, TerminalId));
    private static readonly CurrentUser Karin =
        new("karin", Roles.ShiftLeader, new Unit(UnitType.Terminal, TerminalId));

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 7, 0, 0, TimeSpan.Zero));
    private readonly FakeProblemRepository problems = new();
    private readonly FakeDepartureRepository departures = new();

    [Theory]
    [Trait("Krav", "AK-2.3.1")]
    [InlineData(ReportedDepartureId, false)]
    [InlineData(NextDepartureId, true)]
    public async Task A_read_high_problem_is_flagged_for_everyone_once_its_shift_has_ended(
        int currentDepartureId, bool flagged)
    {
        var problem = Saved(ProblemSeverity.High);
        departures.CurrentByShip[ShipId] = currentDepartureId;
        var service = Service();

        foreach (var user in new[] { Malin, Henrik, Eva })
        {
            var read = await service.GetAsync(user, problem.Id, TestContext.Current.CancellationToken);

            Assert.Equal(flagged, read?.IsFlagged);
        }
    }

    // The shift leader raises a problem from an earlier departure to High, and the answer shows the flag at once.
    [Fact]
    [Trait("Krav", "AK-2.3.1")]
    public async Task A_problem_that_is_changed_to_high_after_its_shift_is_flagged_in_the_answer()
    {
        var problem = Saved(ProblemSeverity.Medium);
        departures.CurrentByShip[ShipId] = NextDepartureId;
        var request = new UpdateProblemRequest
        {
            Category = problem.Category,
            Location = problem.Location,
            Severity = ProblemSeverity.High,
            Description = problem.Description,
        };

        var result = await Service().UpdateAsync(Henrik, problem.Id, request, TestContext.Current.CancellationToken);

        Assert.True(result.Problem?.IsFlagged);
    }

    // In a terminal there is no departure: the shift ends 8 hours after the problem was logged, also in the answer
    // to a change.
    [Theory]
    [Trait("Krav", "AK-2.3.2")]
    [InlineData("07:59:59", false)]
    [InlineData("08:00:00", true)]
    public async Task A_high_problem_in_a_terminal_is_flagged_for_everyone_eight_hours_after_it_was_logged(
        string elapsed, bool flagged)
    {
        var problem = SavedInTerminal();
        time.Advance(TimeSpan.Parse(elapsed));
        var service = Service();

        foreach (var user in new[] { Patrik, Karin, Eva })
        {
            var read = await service.GetAsync(user, problem.Id, TestContext.Current.CancellationToken);

            Assert.Equal(flagged, read?.IsFlagged);
        }

        var request = new UpdateProblemRequest
        {
            Category = problem.Category,
            Location = problem.Location,
            Severity = problem.Severity,
            Description = "Dörren går fortfarande inte att låsa",
        };
        var result = await service.UpdateAsync(Karin, problem.Id, request, TestContext.Current.CancellationToken);
        Assert.Equal(flagged, result.Problem?.IsFlagged);
    }

    private ProblemService Service() => new(problems, departures, new FakeUnitRepository(), time);

    private Problem Saved(ProblemSeverity severity)
    {
        var problem = new Problem
        {
            Id = Guid.NewGuid(),
            ShipId = ShipId,
            ReportedDepartureId = ReportedDepartureId,
            Category = ProblemCategory.Cabin,
            Location = "Hytt 7312",
            Severity = severity,
            Description = "Dörren går inte att låsa",
            Status = ProblemStatus.Open,
            CreatedById = "malin",
            CreatedAt = time.GetUtcNow(),
        };
        problems.Saved.Add(problem);
        return problem;
    }

    private Problem SavedInTerminal()
    {
        var problem = Saved(ProblemSeverity.High);
        problem.ShipId = null;
        problem.ReportedDepartureId = null;
        problem.TerminalId = TerminalId;
        problem.CreatedById = "patrik";
        return problem;
    }
}
