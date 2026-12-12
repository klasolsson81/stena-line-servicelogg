using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

// M-1 in docs/06 (Mätvärden). The shift is the one that ShiftRule decides.
public class MetricsServiceTests
{
    private const int ShipId = 1;
    private const int OtherShipId = 2;
    private const int TerminalId = 1;
    private const int FirstDeparture = 101;
    private const int NextDeparture = 102;

    // 09:00 in Stockholm.
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    private FakeTimeProvider time = new(Now);
    private readonly FakeMetricsRepository repository = new();
    private readonly FakeDepartureRepository departures = new();

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task The_period_is_the_last_30_days()
    {
        var metrics = await Service().GetAsync(TestContext.Current.CancellationToken);

        Assert.Equal((Now.AddDays(-30), Now), (metrics.From, metrics.To));
    }

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task Without_problems_both_measures_are_no_data_yet_and_not_zero_percent()
    {
        var metrics = await Service().GetAsync(TestContext.Current.CancellationToken);

        Assert.All(
            new[] { metrics.FixedWithinShift, metrics.HighOpenOverShift },
            ratio => Assert.Equal((0, 0, null, true), (ratio.Count, ratio.Total, ratio.Percent, ratio.NoDataYet)));
    }

    // Problems that were logged but none fixed is a measured 0 %, which is not the same as no data.
    [Fact]
    [Trait("Krav", "M-1")]
    public async Task Problems_but_none_fixed_within_the_shift_is_zero_percent_and_not_no_data_yet()
    {
        Logged(ProblemSeverity.Low, Now.AddDays(-2), ShipId, FirstDeparture);

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).FixedWithinShift;

        Assert.Equal((0, 1, 0.0, false), (ratio.Count, ratio.Total, ratio.Percent, ratio.NoDataYet));
    }

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task On_a_ship_only_a_problem_fixed_on_the_departure_it_was_reported_on_is_fixed_within_the_shift()
    {
        var sameDeparture = Logged(ProblemSeverity.Low, Now.AddDays(-2), ShipId, FirstDeparture);
        var laterDeparture = Logged(ProblemSeverity.Low, Now.AddDays(-2), ShipId, FirstDeparture);
        var notFixable = Logged(ProblemSeverity.Low, Now.AddDays(-2), ShipId, FirstDeparture);
        Logged(ProblemSeverity.Low, Now.AddDays(-2), ShipId, FirstDeparture);
        Close(sameDeparture, ProblemStatus.Fixed, Now.AddDays(-2).AddHours(1), FirstDeparture);
        Close(laterDeparture, ProblemStatus.Fixed, Now.AddDays(-2).AddHours(1), NextDeparture);
        Close(notFixable, ProblemStatus.CannotBeFixedOnboard, Now.AddDays(-2).AddHours(1), FirstDeparture);
        departures.CurrentByShip[ShipId] = FirstDeparture;

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).FixedWithinShift;

        Assert.Equal((1, 4, 25.0), (ratio.Count, ratio.Total, ratio.Percent));
    }

    // The terminal has the same id as the ship, and a terminal has no departures. Eight hours from creation is the
    // end of the shift (ShiftRule).
    [Theory]
    [Trait("Krav", "M-1")]
    [InlineData("07:59:59", 1)]
    [InlineData("08:00:00", 0)]
    public async Task In_a_terminal_a_problem_fixed_before_eight_hours_have_passed_is_fixed_within_the_shift(
        string elapsed, int expectedCount)
    {
        var problem = Logged(ProblemSeverity.Low, Now.AddDays(-2), terminalId: TerminalId);
        Close(problem, ProblemStatus.Fixed, Now.AddDays(-2) + TimeSpan.Parse(elapsed), resolvedDepartureId: null);

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).FixedWithinShift;

        Assert.Equal((expectedCount, 1), (ratio.Count, ratio.Total));
    }

    // Summer time began on 2026-03-29 at 01:00 UTC. The clock on the wall shows eight hours between 01:30 and 09:30,
    // and seven hours have passed.
    [Fact]
    [Trait("Krav", "M-1")]
    public async Task When_summer_time_begins_the_eight_hours_are_elapsed_hours_and_not_hours_on_the_clock()
    {
        time = new FakeTimeProvider(new DateTimeOffset(2026, 3, 30, 12, 0, 0, TimeSpan.Zero));
        var problem = Logged(ProblemSeverity.Low, new DateTimeOffset(2026, 3, 29, 1, 30, 0, TimeSpan.FromHours(1)),
            terminalId: TerminalId);
        Close(problem, ProblemStatus.Fixed, new DateTimeOffset(2026, 3, 29, 9, 30, 0, TimeSpan.FromHours(2)), null);

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).FixedWithinShift;

        Assert.Equal((1, 1), (ratio.Count, ratio.Total));
    }

    // Summer time ended on 2026-10-25 at 01:00 UTC. The clock shows seven hours between 01:30 and 08:30, and eight
    // hours have passed.
    [Fact]
    [Trait("Krav", "M-1")]
    public async Task When_summer_time_ends_the_eight_hours_are_elapsed_hours_and_not_hours_on_the_clock()
    {
        time = new FakeTimeProvider(new DateTimeOffset(2026, 10, 26, 12, 0, 0, TimeSpan.Zero));
        var problem = Logged(ProblemSeverity.Low, new DateTimeOffset(2026, 10, 25, 1, 30, 0, TimeSpan.FromHours(2)),
            terminalId: TerminalId);
        Close(problem, ProblemStatus.Fixed, new DateTimeOffset(2026, 10, 25, 8, 30, 0, TimeSpan.FromHours(1)), null);

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).FixedWithinShift;

        Assert.Equal((0, 1), (ratio.Count, ratio.Total));
    }

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task Only_the_problems_logged_in_the_last_30_days_count()
    {
        var inside = Logged(ProblemSeverity.Low, Now.AddDays(-29), ShipId, FirstDeparture);
        var outside = Logged(ProblemSeverity.Low, Now.AddDays(-31), ShipId, FirstDeparture);
        Close(inside, ProblemStatus.Fixed, Now.AddDays(-29).AddHours(1), FirstDeparture);
        Close(outside, ProblemStatus.Fixed, Now.AddDays(-31).AddHours(1), FirstDeparture);

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).FixedWithinShift;

        Assert.Equal((1, 1), (ratio.Count, ratio.Total));
    }

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task A_high_problem_that_was_closed_on_a_later_departure_or_after_eight_hours_was_open_over_a_shift()
    {
        var sameDeparture = Logged(ProblemSeverity.High, Now.AddDays(-2), ShipId, FirstDeparture);
        var laterDeparture = Logged(ProblemSeverity.High, Now.AddDays(-2), ShipId, FirstDeparture);
        var terminalInTime = Logged(ProblemSeverity.High, Now.AddDays(-2), terminalId: TerminalId);
        var terminalTooLate = Logged(ProblemSeverity.High, Now.AddDays(-2), terminalId: TerminalId);
        Close(sameDeparture, ProblemStatus.Fixed, Now.AddDays(-2).AddHours(1), FirstDeparture);
        Close(laterDeparture, ProblemStatus.CannotBeFixedOnboard, Now.AddDays(-2).AddHours(1), NextDeparture);
        Close(terminalInTime, ProblemStatus.Fixed, Now.AddDays(-2).AddHours(7), null);
        Close(terminalTooLate, ProblemStatus.Fixed, Now.AddDays(-2).AddHours(9), null);

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).HighOpenOverShift;

        Assert.Equal((2, 4, 50.0), (ratio.Count, ratio.Total, ratio.Percent));
    }

    // An open problem is measured against the shift that is running now: the ship's current departure, or eight hours
    // from the creation in a terminal.
    [Fact]
    [Trait("Krav", "M-1")]
    public async Task An_open_high_problem_is_open_over_a_shift_when_its_departure_is_no_longer_current()
    {
        Logged(ProblemSeverity.High, Now.AddHours(-3), ShipId, FirstDeparture);
        Logged(ProblemSeverity.High, Now.AddHours(-3), OtherShipId, FirstDeparture);
        Logged(ProblemSeverity.High, Now.AddHours(-7), terminalId: TerminalId);
        Logged(ProblemSeverity.High, Now.AddHours(-9), terminalId: OtherShipId);
        departures.CurrentByShip[ShipId] = FirstDeparture;
        departures.CurrentByShip[OtherShipId] = NextDeparture;

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).HighOpenOverShift;

        Assert.Equal((2, 4), (ratio.Count, ratio.Total));
    }

    // After the seeded departures a ship has no current departure, and no shift that the problem can belong to.
    [Fact]
    [Trait("Krav", "M-1")]
    public async Task An_open_high_problem_on_a_ship_without_a_current_departure_is_open_over_a_shift()
    {
        Logged(ProblemSeverity.High, Now.AddHours(-3), ShipId, FirstDeparture);

        var ratio = (await Service().GetAsync(TestContext.Current.CancellationToken)).HighOpenOverShift;

        Assert.Equal((1, 1), (ratio.Count, ratio.Total));
    }

    [Fact]
    [Trait("Krav", "M-1")]
    public async Task Without_high_problems_the_share_of_them_is_no_data_yet_while_the_other_measure_has_data()
    {
        var medium = Logged(ProblemSeverity.Medium, Now.AddDays(-2), ShipId, FirstDeparture);
        Close(medium, ProblemStatus.Fixed, Now.AddDays(-2).AddHours(1), FirstDeparture);

        var metrics = await Service().GetAsync(TestContext.Current.CancellationToken);

        Assert.True(metrics.HighOpenOverShift.NoDataYet);
        Assert.Null(metrics.HighOpenOverShift.Percent);
        Assert.Equal((1, 1, 100.0), (
            metrics.FixedWithinShift.Count, metrics.FixedWithinShift.Total, metrics.FixedWithinShift.Percent));
    }

    private MetricsService Service() => new(repository, departures, new FakeUnitRepository(), time);

    private Problem Logged(
        ProblemSeverity severity, DateTimeOffset createdAt, int? shipId = null, int? reportedDepartureId = null,
        int? terminalId = null)
    {
        var problem = new Problem
        {
            Id = Guid.NewGuid(),
            ShipId = shipId,
            TerminalId = terminalId,
            ReportedDepartureId = reportedDepartureId,
            Category = ProblemCategory.Cabin,
            Location = "Hytt 412",
            Severity = severity,
            Description = "Trasig läslampa",
            Status = ProblemStatus.Open,
            CreatedById = "malin",
            CreatedAt = createdAt,
        };
        repository.Problems.Add(problem);
        return problem;
    }

    private static void Close(
        Problem problem, ProblemStatus status, DateTimeOffset closedAt, int? resolvedDepartureId) =>
        problem.Close(status, "Åtgärdat", "henrik", closedAt, resolvedDepartureId);
}
