using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

// A shift leader says who is responsible for an open problem on the unit (US-2.4). The ShiftLeader policy keeps
// everyone else out before the service is called, so that is tested in the integration tests.
public class ProblemServiceAssignTests
{
    private const int ShipId = 1;
    private const int OtherShipId = 2;
    private const int CurrentDepartureId = 101;

    private static readonly CurrentUser Henrik = new("henrik", Roles.ShiftLeader, new Unit(UnitType.Ship, ShipId));
    private static readonly CurrentUser Karin = new("karin", Roles.ShiftLeader, new Unit(UnitType.Terminal, ShipId));
    private static readonly AssignProblemRequest Jonas = new() { AssigneeName = "Tekniker – Jonas" };

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly FakeProblemRepository problems = new();
    private readonly FakeDepartureRepository departures = new();

    public ProblemServiceAssignTests() => departures.CurrentByShip[ShipId] = CurrentDepartureId;

    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task The_shift_leader_assigns_the_problem_and_the_status_stays_open()
    {
        var problem = Saved(shipId: ShipId);

        var result = await AssignAsync(Henrik, problem.Id, Jonas);

        Assert.Equal(ProblemOutcome.Done, result.Outcome);
        Assert.Equal(("Tekniker – Jonas", ProblemStatus.Open), (problem.AssigneeName, problem.Status));
    }

    // The answer is the problem as V-4 shows it: with the assignee, still open and still changeable.
    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task The_answer_is_the_problem_with_the_assignee()
    {
        var problem = Saved(shipId: ShipId);

        var dto = (await AssignAsync(Henrik, problem.Id, Jonas)).Problem;

        Assert.Equal(
            (problem.Id, "Tekniker – Jonas", ProblemStatus.Open, true),
            (dto?.Id, dto?.AssigneeName, dto?.Status, dto?.CanEdit));
    }

    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task A_new_assignee_replaces_the_old_one()
    {
        var problem = Saved(shipId: ShipId, assignee: "Tekniker – Nils");

        await AssignAsync(Henrik, problem.Id, Jonas);

        Assert.Equal("Tekniker – Jonas", problem.AssigneeName);
    }

    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public async Task The_shift_leader_in_a_terminal_assigns_a_problem_in_the_terminal()
    {
        var problem = Saved(terminalId: ShipId);

        var result = await AssignAsync(Karin, problem.Id, Jonas);

        Assert.Equal(ProblemOutcome.Done, result.Outcome);
        Assert.Equal("Tekniker – Jonas", problem.AssigneeName);
    }

    // A terminal has the same id as a ship, so a mix-up of the columns would show.
    [Fact]
    [Trait("Abuse", "MB-1.2")]
    public async Task A_problem_on_another_unit_is_not_found_and_not_changed()
    {
        var otherShip = Saved(shipId: OtherShipId);
        var terminal = Saved(terminalId: ShipId);

        Assert.Equal(ProblemOutcome.NotFound, (await AssignAsync(Henrik, otherShip.Id, Jonas)).Outcome);
        Assert.Equal(ProblemOutcome.NotFound, (await AssignAsync(Henrik, terminal.Id, Jonas)).Outcome);
        Assert.Null(otherShip.AssigneeName);
        Assert.Null(terminal.AssigneeName);
    }

    [Theory]
    [InlineData(ProblemStatus.Fixed)]
    [InlineData(ProblemStatus.CannotBeFixedOnboard)]
    public async Task A_closed_problem_is_not_found_and_not_changed(ProblemStatus status)
    {
        var problem = Saved(shipId: ShipId, status: status);

        var result = await AssignAsync(Henrik, problem.Id, Jonas);

        Assert.Equal(ProblemOutcome.NotFound, result.Outcome);
        Assert.Null(problem.AssigneeName);
    }

    [Fact]
    public async Task A_problem_that_does_not_exist_is_not_found()
    {
        var result = await AssignAsync(Henrik, Guid.NewGuid(), Jonas);

        Assert.Equal(ProblemOutcome.NotFound, result.Outcome);
    }

    // Another shift leader may have closed the problem since it was read. It is then not assigned (US-2.4).
    [Fact]
    public async Task A_problem_that_someone_closes_meanwhile_is_not_found()
    {
        var problem = Saved(shipId: ShipId);
        problems.ClosedBeforeSave = true;

        var result = await AssignAsync(Henrik, problem.Id, Jonas);

        Assert.Equal(ProblemOutcome.NotFound, result.Outcome);
    }

    private Task<ProblemResult> AssignAsync(CurrentUser user, Guid id, AssignProblemRequest request) =>
        new ProblemService(problems, departures, new FakeUnitRepository(), time)
            .AssignAsync(user, id, request, TestContext.Current.CancellationToken);

    private Problem Saved(
        int? shipId = null,
        int? terminalId = null,
        ProblemStatus status = ProblemStatus.Open,
        string? assignee = null)
    {
        var problem = new Problem
        {
            Id = Guid.NewGuid(),
            ShipId = shipId,
            TerminalId = terminalId,
            ReportedDepartureId = shipId is null ? null : CurrentDepartureId,
            Category = ProblemCategory.Cabin,
            Location = "Hytt 402",
            Severity = ProblemSeverity.Medium,
            Description = "Kranen droppar",
            Status = status,
            AssigneeName = assignee,
            CreatedById = "sara",
            CreatedAt = time.GetUtcNow() - TimeSpan.FromMinutes(30),
        };
        problems.Saved.Add(problem);
        return problem;
    }
}
