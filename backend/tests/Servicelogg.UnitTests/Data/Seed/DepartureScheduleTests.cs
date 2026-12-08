using System.Globalization;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.UnitTests.Data.Seed;

public class DepartureScheduleTests
{
    // 09:00 in Stockholm on Monday 16 November 2026.
    private static readonly DateTimeOffset Now = new(2026, 11, 16, 8, 0, 0, TimeSpan.Zero);

    private static readonly Terminal HomePort = new() { Id = 1, Name = "Terminal Hem" };
    private static readonly Terminal AwayPort = new() { Id = 2, Name = "Terminal Borta" };

    private static readonly Timetable[] Timetables =
    [
        new(new Ship { Id = 1, Name = "M/S Norr" }, "N", HomePort, AwayPort, [new(7, 30), new(12, 0)]),
        new(new Ship { Id = 2, Name = "M/S Söder" }, "S", AwayPort, HomePort, [new(9, 0), new(13, 30)]),
    ];

    [Fact]
    public void Build_starts_400_days_before_today_and_ends_90_days_after()
    {
        var departures = Build(Now);

        // 12 October 2025 is summer time (UTC+2) and 14 February 2027 winter time (UTC+1).
        Assert.Equal(new DateTimeOffset(2025, 10, 12, 5, 30, 0, TimeSpan.Zero), departures.Min(d => d.DepartsAt));
        Assert.Equal(new DateTimeOffset(2027, 2, 14, 12, 30, 0, TimeSpan.Zero), departures.Max(d => d.DepartsAt));
    }

    [Fact]
    public void Build_takes_today_from_the_date_in_Stockholm()
    {
        // 00:30 on 1 January 2027 in Stockholm, while it is still 31 December in UTC.
        var departures = Build(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero));

        // 90 days after 1 January is 1 April 2027, in summer time (UTC+2).
        Assert.Equal(new DateTimeOffset(2027, 4, 1, 11, 30, 0, TimeSpan.Zero), departures.Max(d => d.DepartsAt));
    }

    [Fact]
    public void Build_gives_every_departure_its_own_code()
    {
        Assert.Distinct(Build(Now).Select(d => d.Code));
    }

    // The seed finds the departures it has already added by their codes.
    [Fact]
    public void Build_keeps_the_code_and_time_of_a_departure_when_the_window_moves()
    {
        var today = Build(Now).ToDictionary(d => d.Code, d => d.DepartsAt);

        var stillInWindow = Build(Now.AddDays(1)).Where(d => today.ContainsKey(d.Code)).ToList();

        // All days but the first, with four departures a day, are in both windows.
        Assert.Equal(today.Count - 4, stillInWindow.Count);
        Assert.All(stillInWindow, d => Assert.Equal(today[d.Code], d.DepartsAt));
    }

    [Fact]
    public void Build_lets_every_crossing_take_195_minutes()
    {
        Assert.All(Build(Now), d => Assert.Equal(d.DepartsAt.AddMinutes(195), d.ArrivesAt));
    }

    [Fact]
    public void Build_sails_from_the_home_port_first_and_back_at_the_next_time()
    {
        var day = Build(Now).Where(d => d.Code.StartsWith("AVG-261116-N", StringComparison.Ordinal));

        Assert.Collection(day,
            first => Assert.Equal((HomePort.Id, AwayPort.Id), (first.FromTerminalId, first.ToTerminalId)),
            second => Assert.Equal((AwayPort.Id, HomePort.Id), (second.FromTerminalId, second.ToTerminalId)));
    }

    // Summer time starts at 02:00 on the last Sunday in March and ends at 03:00 on the last Sunday in October.
    [Theory]
    [InlineData("AVG-260328-N1", "2026-03-28T06:30:00Z")]
    [InlineData("AVG-260329-N1", "2026-03-29T05:30:00Z")]
    [InlineData("AVG-261024-N1", "2026-10-24T05:30:00Z")]
    [InlineData("AVG-261025-N1", "2026-10-25T06:30:00Z")]
    public void Build_converts_07_30_in_Stockholm_to_utc_around_daylight_saving_time(string code, string departsAt)
    {
        var departure = Assert.Single(Build(Now), d => d.Code == code);

        Assert.Equal(DateTimeOffset.Parse(departsAt, CultureInfo.InvariantCulture), departure.DepartsAt);
    }

    private static List<Departure> Build(DateTimeOffset now) =>
        DepartureSchedule.Build(now, new FerryRoute { Id = 1, Name = "Rutten" }, Timetables);
}
