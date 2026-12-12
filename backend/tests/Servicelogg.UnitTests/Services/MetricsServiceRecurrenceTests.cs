using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

// M-2 in docs/06 (Mätvärden): the repeated reports of the combinations of category and place that recurred in the
// earlier 30 days, against the latest 30 days. The place is normalized as the top five list does.
public class MetricsServiceRecurrenceTests
{
    private const int ShipId = 1;
    private const int OtherShipId = 2;

    // 09:00 in Stockholm. The period is 2026-11-10 08:00 to now, and the earlier one 2026-10-11 08:00 to 2026-11-10 08:00.
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PeriodStart = Now.AddDays(-30);
    private static readonly DateTimeOffset EarlierStart = Now.AddDays(-60);
    private static readonly DateTimeOffset InEarlier = Now.AddDays(-40);
    private static readonly DateTimeOffset InPeriod = Now.AddDays(-10);

    private readonly FakeTimeProvider time = new(Now);
    private readonly FakeMetricsRepository repository = new();

    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_earlier_period_is_the_30_days_before_the_period()
    {
        var recurrence = (await Metrics()).RecurringProblems;

        Assert.Equal(EarlierStart, recurrence.PreviousFrom);
    }

    [Fact]
    [Trait("Krav", "M-2")]
    public async Task Without_problems_the_route_and_every_ship_are_no_data_yet_and_not_zero_percent()
    {
        var recurrence = (await Metrics()).RecurringProblems;

        Assert.True(recurrence.Reduction.NoDataYet);
        Assert.Null(recurrence.Reduction.Percent);
        Assert.Equal(
            [("Fartyg 1", true), ("Fartyg 2", true)],
            recurrence.Ships.Select(ship => (ship.ShipName, ship.Reduction.NoDataYet)));
    }

    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_reports_of_a_combination_that_recurred_are_counted_before_and_now()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier, 4);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 1);
        Report(ShipId, ProblemCategory.TechnologyAndWifi, "Wifi däck 8", InEarlier, 2);
        Report(ShipId, ProblemCategory.TechnologyAndWifi, "Wifi däck 8", InPeriod, 2);

        var ship = (await Metrics()).RecurringProblems.Ships.Single(s => s.ShipId == ShipId);

        Assert.Equal((2, 6, 3, 50.0), (
            ship.RecurringCombinations, ship.Reduction.Before, ship.Reduction.Now, ship.Reduction.Percent));
    }

    // The place is normalized as in the top five list: the case and the spaces around it do not matter (KF-12).
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_place_is_normalized_as_in_the_top_five_list()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier, 1);
        Report(ShipId, ProblemCategory.Cabin, "  hytt 7312 ", InEarlier, 1);
        Report(ShipId, ProblemCategory.Cabin, "HYTT 7312", InPeriod, 1);

        var ship = (await Metrics()).RecurringProblems.Ships.Single(s => s.ShipId == ShipId);

        Assert.Equal((1, 2, 1), (ship.RecurringCombinations, ship.Reduction.Before, ship.Reduction.Now));
    }

    // One report is no repetition. The combination is not counted before, and what is reported now of it is not either.
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task A_combination_reported_once_in_the_earlier_period_has_not_recurred()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier, 1);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 5);

        var ship = (await Metrics()).RecurringProblems.Ships.Single(s => s.ShipId == ShipId);

        Assert.Equal((0, true), (ship.RecurringCombinations, ship.Reduction.NoDataYet));
    }

    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_same_category_and_place_on_two_ships_are_two_combinations()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 412", InEarlier, 1);
        Report(OtherShipId, ProblemCategory.Cabin, "Hytt 412", InEarlier, 1);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 412", InPeriod, 1);

        var recurrence = (await Metrics()).RecurringProblems;

        Assert.All(recurrence.Ships, ship => Assert.True(ship.Reduction.NoDataYet));
        Assert.True(recurrence.Reduction.NoDataYet);
    }

    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_route_adds_up_the_ships_and_a_rise_is_a_negative_percent()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier, 2);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 1);
        Report(OtherShipId, ProblemCategory.Cleaning, "Toalett däck 6", InEarlier, 2);
        Report(OtherShipId, ProblemCategory.Cleaning, "Toalett däck 6", InPeriod, 5);

        var recurrence = (await Metrics()).RecurringProblems;

        Assert.Equal((4, 6), (recurrence.Reduction.Before, recurrence.Reduction.Now));
        Assert.Equal(
            [("Fartyg 1", 50.0), ("Fartyg 2", -150.0)],
            recurrence.Ships.Select(ship => (ship.ShipName, ship.Reduction.Percent!.Value)));
        Assert.Equal(-50.0, recurrence.Reduction.Percent);
    }

    // A terminal has no ship, so its problems are not part of M-2.
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task Problems_in_a_terminal_are_not_counted()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier, 2);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 1);
        for (var i = 0; i < 3; i++)
        {
            repository.Problems.Add(Problem(null, ProblemCategory.Cabin, "Hytt 7312", InEarlier, terminalId: ShipId));
            repository.Problems.Add(Problem(null, ProblemCategory.Cabin, "Hytt 7312", InPeriod, terminalId: ShipId));
        }

        var recurrence = (await Metrics()).RecurringProblems;

        Assert.Equal((2, 1), (recurrence.Reduction.Before, recurrence.Reduction.Now));
    }

    // The combinations that occur at least twice in the period, which is the rolling window in "Vad som mäts" of docs/06.
    // A combination reported once is not one of them, and the place is normalized as in the top five list.
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_recurring_combinations_now_are_those_reported_at_least_twice_in_the_period()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 1);
        Report(ShipId, ProblemCategory.Cabin, " HYTT 7312", InPeriod, 1);
        Report(ShipId, ProblemCategory.Cleaning, "Toalett däck 6", InPeriod, 1);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier, 5);
        Report(ShipId, ProblemCategory.Cleaning, "Toalett däck 6", InEarlier, 2);

        var ship = (await Metrics()).RecurringProblems.Ships.Single(s => s.ShipId == ShipId);

        // Two combinations recurred before and one now, so the number of the period is not the one of the earlier period.
        Assert.Equal((2, 1, 2), (ship.RecurringCombinations, ship.RecurringCombinationsNow, ship.TopFiveReports));
    }

    // The top five list shows five combinations, so the reports of a sixth are not part of the number. It is the number
    // of the list in V-7: the most reported combinations of the period.
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_top_five_reports_are_the_reports_of_the_five_most_reported_combinations()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 1", InPeriod, 7);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 2", InPeriod, 6);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 3", InPeriod, 5);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 4", InPeriod, 4);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 5", InPeriod, 3);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 6", InPeriod, 2);

        var ship = (await Metrics()).RecurringProblems.Ships.Single(s => s.ShipId == ShipId);

        Assert.Equal((6, 25), (ship.RecurringCombinationsNow, ship.TopFiveReports));
    }

    // The numbers are the ship's: a terminal and another ship with the same combination do not add to them.
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_numbers_of_a_ship_leave_out_terminals_and_other_ships()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 2);
        Report(OtherShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 3);
        for (var i = 0; i < 4; i++)
        {
            repository.Problems.Add(Problem(null, ProblemCategory.Cabin, "Hytt 7312", InPeriod, terminalId: ShipId));
        }

        var ships = (await Metrics()).RecurringProblems.Ships;

        Assert.Equal(
            [(ShipId, 1, 2), (OtherShipId, 1, 3)],
            ships.Select(ship => (ship.ShipId, ship.RecurringCombinationsNow, ship.TopFiveReports)));
    }

    [Fact]
    [Trait("Krav", "M-2")]
    public async Task A_ship_without_problems_has_no_recurring_combinations_and_no_top_five_reports()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InPeriod, 2);

        var ship = (await Metrics()).RecurringProblems.Ships.Single(s => s.ShipId == OtherShipId);

        Assert.Equal((0, 0, 0), (ship.RecurringCombinations, ship.RecurringCombinationsNow, ship.TopFiveReports));
    }

    // The earlier period ends where the period starts: a problem logged at that moment belongs to the period, and
    // one logged a moment before it to the earlier period. The start of the earlier period is its own.
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task The_periods_meet_at_the_start_of_the_period_without_overlap_or_gap()
    {
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", EarlierStart, 1);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", PeriodStart.AddTicks(-1), 1);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", PeriodStart, 1);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", EarlierStart.AddTicks(-1), 1);

        var reduction = (await Metrics()).RecurringProblems.Reduction;

        Assert.Equal((2, 1), (reduction.Before, reduction.Now));
    }

    // Closed problems count like open ones, also one that cannot be fixed on board (AK-3.1.1).
    [Fact]
    [Trait("Krav", "M-2")]
    public async Task Closed_problems_count_like_open_ones()
    {
        var closed = Problem(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier);
        closed.Close(ProblemStatus.CannotBeFixedOnboard, "Måste bytas i land", "henrik", InEarlier.AddHours(1), 101);
        repository.Problems.Add(closed);
        Report(ShipId, ProblemCategory.Cabin, "Hytt 7312", InEarlier, 1);

        var reduction = (await Metrics()).RecurringProblems.Reduction;

        Assert.Equal(2, reduction.Before);
    }

    private async Task<MetricsDto> Metrics() => await new MetricsService(
        repository, new FakeDepartureRepository(), new FakeUnitRepository(), time)
        .GetAsync(TestContext.Current.CancellationToken);

    private void Report(int shipId, ProblemCategory category, string location, DateTimeOffset createdAt, int times)
    {
        for (var i = 0; i < times; i++)
        {
            repository.Problems.Add(Problem(shipId, category, location, createdAt));
        }
    }

    private static Problem Problem(
        int? shipId, ProblemCategory category, string location, DateTimeOffset createdAt, int? terminalId = null) => new()
        {
            Id = Guid.NewGuid(),
            ShipId = shipId,
            TerminalId = terminalId,
            ReportedDepartureId = shipId is null ? null : 101,
            Category = category,
            Location = location,
            Severity = ProblemSeverity.Medium,
            Description = "Trasig läslampa",
            Status = ProblemStatus.Open,
            CreatedById = "malin",
            CreatedAt = createdAt,
        };
}
