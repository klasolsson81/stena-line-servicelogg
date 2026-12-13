using Microsoft.EntityFrameworkCore;

namespace Servicelogg.IntegrationTests;

// Looks up the seed's departures and passenger messages by the ship's name, at the time of the fake clock.
public static class SeededMessages
{
    // The ship's current departure: its first departure that has not arrived.
    public static Task<int> CurrentDepartureIdAsync(this ApiFactory api, string shipName) =>
        api.DepartureIdNextToAsync(shipName, 0);

    // The departure step places after the current one, or before it when step is negative.
    public static async Task<int> DepartureIdNextToAsync(this ApiFactory api, string shipName, int step)
    {
        var now = api.Time.GetUtcNow();
        return step >= 0
            ? await api.QueryDatabaseAsync(db => db.Departures
                .Where(d => d.Ship.Name == shipName && d.ArrivesAt > now)
                .OrderBy(d => d.ArrivesAt)
                .Skip(step)
                .Select(d => d.Id)
                .FirstAsync(TestContext.Current.CancellationToken))
            : await api.QueryDatabaseAsync(db => db.Departures
                .Where(d => d.Ship.Name == shipName && d.ArrivesAt <= now)
                .OrderByDescending(d => d.ArrivesAt)
                .Skip(-step - 1)
                .Select(d => d.Id)
                .FirstAsync(TestContext.Current.CancellationToken));
    }

    public static Task<Guid> VisibleMessageIdAsync(this ApiFactory api, int departureId) =>
        api.QueryDatabaseAsync(db => db.PassengerMessages
            .Where(m => m.DepartureId == departureId && !m.IsHidden)
            .OrderBy(m => m.CreatedAt)
            .Select(m => m.Id)
            .FirstAsync(TestContext.Current.CancellationToken));

    public static Task<int> CountMessagesAsync(this ApiFactory api, int? departureId = null) =>
        api.QueryDatabaseAsync(db => db.PassengerMessages
            .Where(m => departureId == null || m.DepartureId == departureId)
            .CountAsync(TestContext.Current.CancellationToken));

    public static Task<string> MessageTextAsync(this ApiFactory api, Guid id) =>
        api.QueryDatabaseAsync(db => db.PassengerMessages
            .Where(m => m.Id == id)
            .Select(m => m.Text)
            .SingleAsync(TestContext.Current.CancellationToken));

    public static Task<bool> IsHiddenAsync(this ApiFactory api, Guid id) =>
        api.QueryDatabaseAsync(db => db.PassengerMessages
            .Where(m => m.Id == id)
            .Select(m => m.IsHidden)
            .SingleAsync(TestContext.Current.CancellationToken));
}
