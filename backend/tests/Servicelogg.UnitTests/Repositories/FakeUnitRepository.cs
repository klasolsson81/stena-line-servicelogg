using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// The route's ships and terminals, in the order the repository sorts them: by name.
public class FakeUnitRepository : IUnitRepository
{
    public List<Ship> Ships { get; } = [new() { Id = 1, Name = "Fartyg 1" }, new() { Id = 2, Name = "Fartyg 2" }];

    public List<Terminal> Terminals { get; } =
        [new() { Id = 1, Name = "Terminal 1" }, new() { Id = 2, Name = "Terminal 2" }];

    public Task<List<Ship>> ListShipsAsync(CancellationToken cancellationToken) => Task.FromResult(Ships);

    public Task<List<Terminal>> ListTerminalsAsync(CancellationToken cancellationToken) => Task.FromResult(Terminals);

    public Task<string?> FindNameAsync(Unit unit, CancellationToken cancellationToken) => Task.FromResult(
        unit.Type == UnitType.Ship
            ? Ships.SingleOrDefault(s => s.Id == unit.Id)?.Name
            : Terminals.SingleOrDefault(t => t.Id == unit.Id)?.Name);
}
