namespace Servicelogg.Api.Domain;

// The customer's day runs from midnight to midnight in Europe/Stockholm, also when the server runs in another time zone.
public static class CustomerDay
{
    public static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    // The customer's date at the time.
    public static DateOnly DateOf(DateTimeOffset time) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, TimeZone).DateTime);

    // The end of the customer's day that the time falls on, in UTC: the next midnight in Stockholm.
    public static DateTimeOffset EndOf(DateTimeOffset time) => ToUtc(DateOf(time).AddDays(1), TimeOnly.MinValue);

    public static DateTimeOffset ToUtc(DateOnly date, TimeOnly localTime)
    {
        var local = date.ToDateTime(localTime, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, TimeZone), TimeSpan.Zero);
    }
}
