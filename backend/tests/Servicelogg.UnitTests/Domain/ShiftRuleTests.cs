using System.Globalization;
using Servicelogg.Api.Domain;

namespace Servicelogg.UnitTests.Domain;

public class ShiftRuleTests
{
    private const int ReportedDepartureId = 101;
    private const int NextDepartureId = 102;

    // 08:00 in Stockholm, as in AK-1.3.2.
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 10, 7, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Krav", "AK-1.3.1")]
    public void On_a_ship_the_shift_lasts_while_the_departure_it_was_reported_on_is_current()
    {
        var problem = OnShip();

        Assert.False(ShiftRule.HasEnded(problem, ReportedDepartureId, CreatedAt.AddHours(10)));
    }

    [Fact]
    [Trait("Krav", "AK-1.3.3")]
    public void On_a_ship_the_shift_has_ended_when_the_next_departure_is_current()
    {
        var problem = OnShip();

        Assert.True(ShiftRule.HasEnded(problem, NextDepartureId, CreatedAt.AddMinutes(1)));
    }

    // After the seeded departures there is no current departure, and no shift that the problem belongs to.
    [Fact]
    public void On_a_ship_without_a_current_departure_the_shift_has_ended()
    {
        var problem = OnShip();

        Assert.True(ShiftRule.HasEnded(problem, currentDepartureId: null, CreatedAt.AddMinutes(1)));
    }

    // 15:59:59 is within the shift, and from 16:00:00 the shift has ended. A terminal has no departures, so a
    // departure id makes no difference.
    [Theory]
    [Trait("Krav", "AK-1.3.2")]
    [InlineData("07:59:59", false)]
    [InlineData("08:00:00", true)]
    [InlineData("08:00:01", true)]
    [InlineData("1.00:00:00", true)]
    public void In_a_terminal_the_shift_ends_eight_hours_after_the_problem_was_created(string elapsed, bool ended)
    {
        var problem = InTerminal();
        var now = CreatedAt + TimeSpan.Parse(elapsed, CultureInfo.InvariantCulture);

        Assert.Equal(ended, ShiftRule.HasEnded(problem, currentDepartureId: null, now));
        Assert.Equal(ended, ShiftRule.HasEnded(problem, ReportedDepartureId, now));
    }

    [Fact]
    [Trait("Krav", "AK-1.3.2")]
    public void In_a_terminal_the_shift_has_not_ended_when_the_problem_has_just_been_created()
    {
        Assert.False(ShiftRule.HasEnded(InTerminal(), currentDepartureId: null, CreatedAt));
    }

    // Summer time begins at 02:00 on 28 March 2027 in Stockholm. A problem created at midnight is 8 hours old at 07:00
    // UTC, when the clock in Stockholm says 09:00: the shift is 8 hours of elapsed time, not of clock time.
    [Theory]
    [Trait("Krav", "AK-1.3.2")]
    [InlineData("2027-03-28T06:59:59Z", false)]
    [InlineData("2027-03-28T07:00:00Z", true)]
    public void In_a_terminal_the_shift_is_eight_hours_of_elapsed_time_also_when_summer_time_begins(
        string now, bool ended)
    {
        var problem = InTerminal();
        problem.CreatedAt = DateTimeOffset.Parse("2027-03-27T23:00:00Z", CultureInfo.InvariantCulture);

        var at = DateTimeOffset.Parse(now, CultureInfo.InvariantCulture);

        Assert.Equal(ended, ShiftRule.HasEnded(problem, currentDepartureId: null, at));
    }

    // A high problem that is still open after its shift is flagged in V-2 (US-2.3, KF-11).
    [Fact]
    [Trait("Krav", "AK-2.3.1")]
    public void On_a_ship_a_high_problem_is_flagged_once_the_next_departure_is_current()
    {
        var problem = OnShip();
        problem.Severity = ProblemSeverity.High;

        Assert.False(ShiftRule.IsFlagged(problem, ReportedDepartureId, CreatedAt.AddHours(1)));
        Assert.True(ShiftRule.IsFlagged(problem, NextDepartureId, CreatedAt.AddHours(1)));
    }

    // Created at 08:00:00 in Stockholm: not flagged at 15:59:59, flagged from 16:00:00.
    [Theory]
    [Trait("Krav", "AK-2.3.2")]
    [InlineData("07:59:59", false)]
    [InlineData("08:00:00", true)]
    [InlineData("1.00:00:00", true)]
    public void In_a_terminal_a_high_problem_is_flagged_from_eight_hours_after_it_was_created(
        string elapsed, bool flagged)
    {
        var problem = InTerminal();
        problem.Severity = ProblemSeverity.High;
        var now = CreatedAt + TimeSpan.Parse(elapsed, CultureInfo.InvariantCulture);

        Assert.Equal(flagged, ShiftRule.IsFlagged(problem, currentDepartureId: null, now));
    }

    [Theory]
    [InlineData(ProblemSeverity.Medium)]
    [InlineData(ProblemSeverity.Low)]
    public void Only_a_high_problem_is_flagged(ProblemSeverity severity)
    {
        var problem = OnShip();
        problem.Severity = severity;

        Assert.False(ShiftRule.IsFlagged(problem, NextDepartureId, CreatedAt.AddHours(1)));
    }

    [Theory]
    [InlineData(ProblemStatus.Fixed)]
    [InlineData(ProblemStatus.CannotBeFixedOnboard)]
    public void A_closed_problem_is_not_flagged(ProblemStatus status)
    {
        var problem = OnShip();
        problem.Severity = ProblemSeverity.High;
        problem.Status = status;

        Assert.False(ShiftRule.IsFlagged(problem, NextDepartureId, CreatedAt.AddHours(1)));
    }

    private static Problem OnShip() => new()
    {
        ShipId = 1,
        ReportedDepartureId = ReportedDepartureId,
        Location = "Hytt 412",
        Description = "Trasig läslampa",
        CreatedById = "malin",
        CreatedAt = CreatedAt,
    };

    private static Problem InTerminal() => new()
    {
        TerminalId = 1,
        Location = "Incheckning",
        Description = "Skylten är trasig",
        CreatedById = "patrik",
        CreatedAt = CreatedAt,
    };
}
