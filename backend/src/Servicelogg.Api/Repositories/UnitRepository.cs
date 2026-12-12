using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class UnitRepository(AppDbContext db) : IUnitRepository
{
    public Task<List<Ship>> ListShipsAsync(CancellationToken cancellationToken) =>
        db.Ships.AsNoTracking().OrderBy(s => s.Name).ToListAsync(cancellationToken);

    public Task<List<Terminal>> ListTerminalsAsync(CancellationToken cancellationToken) =>
        db.Terminals.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken);

    // Ships and terminals have ids of their own, so the unit's type decides which table its id is looked up in.
    public Task<string?> FindNameAsync(Unit unit, CancellationToken cancellationToken) => unit.Type switch
    {
        UnitType.Ship => db.Ships
            .Where(s => s.Id == unit.Id)
            .Select(s => s.Name)
            .SingleOrDefaultAsync(cancellationToken),
        UnitType.Terminal => db.Terminals
            .Where(t => t.Id == unit.Id)
            .Select(t => t.Name)
            .SingleOrDefaultAsync(cancellationToken),
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit.Type, "A unit is a ship or a terminal."),
    };
}
