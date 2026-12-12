using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;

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
}
