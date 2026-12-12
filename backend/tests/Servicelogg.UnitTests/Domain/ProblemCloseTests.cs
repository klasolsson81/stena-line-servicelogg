using Servicelogg.Api.Domain;

namespace Servicelogg.UnitTests.Domain;

// Closing is the problem's own rule (docs/06, Domänlogik): only an open problem is closed, to a closed status and with
// a note. Nothing is deleted, so a closed problem is the archive (KF-6).
public class ProblemCloseTests
{
    private const int ReportedDepartureId = 101;
    private const int ResolvedDepartureId = 102;

    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 10, 7, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ClosedAt = CreatedAt.AddHours(2);

    [Fact]
    [Trait("Krav", "AK-2.1.1")]
    public void Closing_sets_the_status_the_note_the_closer_the_time_and_the_departure()
    {
        var problem = OpenProblem();

        problem.Close(ProblemStatus.Fixed, "Bytt trasig säkring", "henrik", ClosedAt, ResolvedDepartureId);

        Assert.Equal(
            (ProblemStatus.Fixed, "Bytt trasig säkring", "henrik", ClosedAt, ResolvedDepartureId),
            (problem.Status, problem.ClosingNote, problem.ClosedById, problem.ClosedAt, problem.ResolvedDepartureId));
    }

    [Fact]
    [Trait("Krav", "AK-2.1.2")]
    public void Cannot_be_fixed_onboard_also_closes_the_problem_and_a_terminal_has_no_departure()
    {
        var problem = OpenProblem();
        problem.ShipId = null;
        problem.ReportedDepartureId = null;
        problem.TerminalId = 1;

        problem.Close(ProblemStatus.CannotBeFixedOnboard, "Kräver extern elektriker", "karin", ClosedAt, null);

        Assert.Equal(
            (ProblemStatus.CannotBeFixedOnboard, "Kräver extern elektriker", (int?)null),
            (problem.Status, problem.ClosingNote, problem.ResolvedDepartureId));
    }

    // What was reported stays as it was, so the archive shows the problem as it was logged.
    [Fact]
    public void Closing_leaves_what_was_reported()
    {
        var problem = OpenProblem();

        problem.Close(ProblemStatus.Fixed, "Bytt trasig säkring", "henrik", ClosedAt, ResolvedDepartureId);

        Assert.Equal(
            (1, ReportedDepartureId, "malin", CreatedAt, "Hytt 412", "Trasig läslampa"),
            (problem.ShipId, problem.ReportedDepartureId, problem.CreatedById, problem.CreatedAt, problem.Location,
                problem.Description));
    }

    [Theory]
    [Trait("Krav", "AK-2.1.3")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \t\n ")]
    public void A_problem_is_not_closed_without_a_note(string note)
    {
        var problem = OpenProblem();

        Assert.Throws<ArgumentException>(() =>
            problem.Close(ProblemStatus.Fixed, note, "henrik", ClosedAt, ResolvedDepartureId));
        Assert.Equal((ProblemStatus.Open, null), (problem.Status, problem.ClosingNote));
    }

    [Fact]
    public void A_problem_is_not_closed_to_open()
    {
        var problem = OpenProblem();

        Assert.Throws<ArgumentException>(() =>
            problem.Close(ProblemStatus.Open, "Bytt trasig säkring", "henrik", ClosedAt, ResolvedDepartureId));
        Assert.Null(problem.ClosedAt);
    }

    // A closed problem is not closed again, so the first closer, time and note stay (UC-4.F1).
    [Fact]
    public void A_closed_problem_is_not_closed_again()
    {
        var problem = OpenProblem();
        problem.Close(ProblemStatus.Fixed, "Bytt trasig säkring", "henrik", ClosedAt, ResolvedDepartureId);

        Assert.Throws<InvalidOperationException>(() =>
            problem.Close(ProblemStatus.CannotBeFixedOnboard, "Igen", "anders", ClosedAt.AddHours(1), null));
        Assert.Equal(
            (ProblemStatus.Fixed, "Bytt trasig säkring", "henrik", ClosedAt),
            (problem.Status, problem.ClosingNote, problem.ClosedById, problem.ClosedAt));
    }

    private static Problem OpenProblem() => new()
    {
        ShipId = 1,
        ReportedDepartureId = ReportedDepartureId,
        Category = ProblemCategory.Cabin,
        Location = "Hytt 412",
        Severity = ProblemSeverity.Medium,
        Description = "Trasig läslampa",
        Status = ProblemStatus.Open,
        CreatedById = "malin",
        CreatedAt = CreatedAt,
    };
}
