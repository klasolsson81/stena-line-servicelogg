using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class PublicDepartureRepository(AppDbContext db) : IPublicDepartureRepository
{
    // The id breaks a tie between two departures at the same time, so the order is the same each time.
    public async Task<IReadOnlyList<Departure>> ListDepartingAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await WithShipAndTerminals()
            .Where(d => d.DepartsAt >= from && d.DepartsAt < to)
            .OrderBy(d => d.DepartsAt)
            .ThenBy(d => d.Id)
            .ToListAsync(cancellationToken);

    public Task<Departure?> FindAsync(int id, CancellationToken cancellationToken) =>
        WithShipAndTerminals().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    // A hidden message is never read, so it cannot reach the public page by mistake.
    public async Task<IReadOnlyList<PassengerMessage>> ListVisibleMessagesAsync(
        int departureId, CancellationToken cancellationToken) =>
        await db.PassengerMessages.AsNoTracking()
            .Where(m => m.DepartureId == departureId && !m.IsHidden)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .ToListAsync(cancellationToken);

    private IQueryable<Departure> WithShipAndTerminals() =>
        db.Departures.AsNoTracking().Include(d => d.Ship).Include(d => d.FromTerminal).Include(d => d.ToTerminal);
}
