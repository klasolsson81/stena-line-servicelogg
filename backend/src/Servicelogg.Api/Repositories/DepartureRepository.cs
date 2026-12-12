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
        CurrentOf(db.Departures.AsNoTracking().Include(d => d.FromTerminal).Include(d => d.ToTerminal), shipId, now)
            .FirstOrDefaultAsync(cancellationToken);

    // The ship's current departure comes first: the first one that has not arrived yet. Uses the index on
    // (ShipId, ArrivesAt).
    private static IQueryable<Departure> CurrentOf(IQueryable<Departure> departures, int shipId, DateTimeOffset now) =>
        departures
            .Where(d => d.ShipId == shipId && d.ArrivesAt > now)
            .OrderBy(d => d.ArrivesAt);
}
