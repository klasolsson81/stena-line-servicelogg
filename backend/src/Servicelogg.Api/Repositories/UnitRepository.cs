using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class UnitRepository(AppDbContext db) : IUnitRepository
{
    public Task<List<Ship>> ListShipsAsync(CancellationToken cancellationToken) => Task.FromResult(new List<Ship>());

    public Task<List<Terminal>> ListTerminalsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new List<Terminal>());

    public Task<string?> FindNameAsync(Unit unit, CancellationToken cancellationToken) =>
        Task.FromResult<string?>(db.ContextId.ToString());
}
