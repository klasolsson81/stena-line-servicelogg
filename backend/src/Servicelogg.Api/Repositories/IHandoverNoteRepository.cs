using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public interface IHandoverNoteRepository
{
    void Add(HandoverNote note);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    // The note with its author, or null when there is none.
    Task<HandoverNote?> FindAsync(Guid id, CancellationToken cancellationToken);

    // The newest note of the unit with its author, or null when the unit has none. The unit is part of the query.
    Task<HandoverNote?> FindLatestAsync(Unit unit, CancellationToken cancellationToken);

    Task<bool> UnitExistsAsync(Unit unit, CancellationToken cancellationToken);
}
