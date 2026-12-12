using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class DepartureRepository(AppDbContext db) : IDepartureRepository
{
    // Uses the index on (ShipId, ArrivesAt).
    public Task<int?> FindCurrentIdAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Departures
            .Where(d => d.ShipId == shipId && d.ArrivesAt > now)
            .OrderBy(d => d.ArrivesAt)
            .Select(d => (int?)d.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Departure?> FindCurrentAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Departures
            .AsNoTracking()
            .Include(d => d.FromTerminal)
            .Include(d => d.ToTerminal)
            .Where(d => d.ShipId == shipId && d.ArrivesAt > now)
            .OrderBy(d => d.ArrivesAt)
            .FirstOrDefaultAsync(cancellationToken);
}
