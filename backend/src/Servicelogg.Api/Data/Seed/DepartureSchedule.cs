using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Seed;

public record Timetable(Ship Ship, string CodeLetter, Terminal HomePort, Terminal AwayPort, TimeOnly[] LocalTimes);

// Departures for every day from 400 days before today to 90 days after today, in the customer's time zone.
// A ship sails from its home port at the first time of the day, back at the second, and so on.
public static class DepartureSchedule
{
    public const int DaysBack = 400;
    public const int DaysAhead = 90;
    public static readonly TimeSpan CrossingTime = TimeSpan.FromMinutes(195);

    private static readonly TimeZoneInfo CustomerTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    public static List<Departure> Build(DateTimeOffset now, FerryRoute route, IEnumerable<Timetable> timetables)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, CustomerTimeZone).DateTime);
        var departures = new List<Departure>();

        for (var date = today.AddDays(-DaysBack); date <= today.AddDays(DaysAhead); date = date.AddDays(1))
        {
            foreach (var timetable in timetables)
            {
                for (var slot = 0; slot < timetable.LocalTimes.Length; slot++)
                {
                    var outbound = slot % 2 == 0;
                    var departsAt = ToUtc(date, timetable.LocalTimes[slot]);
                    departures.Add(new Departure
                    {
                        Code = $"AVG-{date:yyMMdd}-{timetable.CodeLetter}{slot + 1}",
                        RouteId = route.Id,
                        ShipId = timetable.Ship.Id,
                        FromTerminalId = outbound ? timetable.HomePort.Id : timetable.AwayPort.Id,
                        ToTerminalId = outbound ? timetable.AwayPort.Id : timetable.HomePort.Id,
                        DepartsAt = departsAt,
                        ArrivesAt = departsAt + CrossingTime,
                    });
                }
            }
        }

        return departures;
    }

    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly localTime)
    {
        var local = date.ToDateTime(localTime, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, CustomerTimeZone), TimeSpan.Zero);
    }
}
