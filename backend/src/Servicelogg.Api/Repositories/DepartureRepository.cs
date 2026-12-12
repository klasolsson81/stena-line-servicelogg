using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class DepartureRepository(AppDbContext db) : IDepartureRepository
{
    public Task<int?> FindCurrentIdAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken) =>
        CurrentOf(db.Departures, shipId, now)
            .Select(d => (int?)d.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Departure?> FindCurrentAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken) =>
        CurrentOf(WithTerminals(), shipId, now).FirstOrDefaultAsync(cancellationToken);

    public Task<int?> FindShipIdAsync(int departureId, CancellationToken cancellationToken) =>
        db.Departures
            .Where(d => d.Id == departureId)
            .Select(d => (int?)d.ShipId)
            .FirstOrDefaultAsync(cancellationToken);

    // The day is the one the current departure sails on, so a ship that has arrived for the night gets tomorrow's
    // first departure and the rest of that day.
    public async Task<IReadOnlyList<Departure>> ListCurrentDayAsync(
        int shipId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var current = await FindCurrentAsync(shipId, now, cancellationToken);
        if (current is null)
        {
            return [];
        }

        var endOfDay = CustomerDay.EndOf(current.DepartsAt);
        return await CurrentOf(WithTerminals(), shipId, now)
            .Where(d => d.DepartsAt < endOfDay)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Departure> WithTerminals() =>
        db.Departures.AsNoTracking().Include(d => d.FromTerminal).Include(d => d.ToTerminal);

    // The ship's current departure comes first: the first one that has not arrived yet. Uses the index on
    // (ShipId, ArrivesAt).
    private static IQueryable<Departure> CurrentOf(IQueryable<Departure> departures, int shipId, DateTimeOffset now) =>
        departures
            .Where(d => d.ShipId == shipId && d.ArrivesAt > now)
            .OrderBy(d => d.ArrivesAt);
}
