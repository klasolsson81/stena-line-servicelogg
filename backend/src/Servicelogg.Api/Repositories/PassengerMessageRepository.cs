using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class PassengerMessageRepository(AppDbContext db) : IPassengerMessageRepository
{
    public void Add(PassengerMessage message) => db.PassengerMessages.Add(message);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public Task<PassengerMessage?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        WithNames().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<PassengerMessage?> FindOnDepartureToChangeAsync(
        Guid id, int departureId, CancellationToken cancellationToken) =>
        db.PassengerMessages.FirstOrDefaultAsync(m => m.Id == id && m.DepartureId == departureId, cancellationToken);

    // The id breaks a tie between two messages with the same time, so the order is the same each time.
    public async Task<IReadOnlyList<PassengerMessage>> ListForDeparturesAsync(
        IReadOnlyCollection<int> departureIds, CancellationToken cancellationToken) =>
        await WithNames()
            .Where(m => departureIds.Contains(m.DepartureId))
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .ToListAsync(cancellationToken);

    private IQueryable<PassengerMessage> WithNames() =>
        db.PassengerMessages.AsNoTracking().Include(m => m.CreatedBy).Include(m => m.ChangedBy);
}
