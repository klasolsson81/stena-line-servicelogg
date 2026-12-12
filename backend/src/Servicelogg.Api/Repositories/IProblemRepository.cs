using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public interface IProblemRepository
{
    void Add(Problem problem);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    // Saves the changes to a problem that is still open in the database. False, and nothing saved, when someone else
    // closed it after it was read.
    Task<bool> SaveIfStillOpenAsync(CancellationToken cancellationToken);

    // Any problem on the route, open or closed, with its unit, departures and people.
    Task<Problem?> FindAsync(Guid id, CancellationToken cancellationToken);

    // Only an open problem on the unit, with its unit, departures and people. The filter is part of the query.
    Task<Problem?> FindOpenOnUnitAsync(Guid id, Unit unit, CancellationToken cancellationToken);

    // The open problems on the unit, with their unit, departures and people. The filter is part of the query.
    Task<List<Problem>> ListOpenOnUnitAsync(Unit unit, CancellationToken cancellationToken);

    // As FindOpenOnUnitAsync, but tracked, so that SaveChangesAsync saves what the service changes.
    Task<Problem?> FindOpenOnUnitToChangeAsync(Guid id, Unit unit, CancellationToken cancellationToken);
}
