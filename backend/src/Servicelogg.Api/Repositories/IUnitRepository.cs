using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public interface IUnitRepository
{
    // Sorted by name.
    Task<List<Ship>> ListShipsAsync(CancellationToken cancellationToken);

    // Sorted by name.
    Task<List<Terminal>> ListTerminalsAsync(CancellationToken cancellationToken);

    // Null when there is no such ship or terminal.
    Task<string?> FindNameAsync(Unit unit, CancellationToken cancellationToken);
}
