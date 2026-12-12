using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class ProblemRepository(AppDbContext db) : IProblemRepository
{
    public void Add(Problem problem) => db.Problems.Add(problem);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    // Status is a concurrency token, so the UPDATE has "Status" = 'Open' in its WHERE clause and changes no row when
    // the problem was closed after it was read.
    public async Task<bool> SaveIfStillOpenAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public Task<Problem?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    // The unit and the status are part of the WHERE clause, so a problem outside them is never read (#42).
    public Task<Problem?> FindOpenOnUnitAsync(Guid id, Unit unit, CancellationToken cancellationToken) =>
        OpenOnUnit(WithDetails(), unit).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    // AsTracking after WithDetails' AsNoTracking: the last of them decides.
    public Task<Problem?> FindOpenOnUnitToChangeAsync(Guid id, Unit unit, CancellationToken cancellationToken) =>
        OpenOnUnit(WithDetails().AsTracking(), unit).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    private static IQueryable<Problem> OpenOnUnit(IQueryable<Problem> problems, Unit unit) =>
        problems.Where(p => p.Status == ProblemStatus.Open).Where(OnUnit(unit));

    // Ships and terminals have ids of their own, so the unit's type decides which column its id is compared with.
    private static Expression<Func<Problem, bool>> OnUnit(Unit unit) => unit.Type switch
    {
        UnitType.Ship => p => p.ShipId == unit.Id,
        UnitType.Terminal => p => p.TerminalId == unit.Id,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit.Type, "A unit is a ship or a terminal."),
    };

    // What ProblemDto shows: the unit's name, the departures' codes and terminals, and the people's names.
    private IQueryable<Problem> WithDetails() => db.Problems
        .AsNoTracking()
        .Include(p => p.Ship)
        .Include(p => p.Terminal)
        .Include(p => p.ReportedDeparture!.FromTerminal)
        .Include(p => p.ReportedDeparture!.ToTerminal)
        .Include(p => p.ResolvedDeparture!.FromTerminal)
        .Include(p => p.ResolvedDeparture!.ToTerminal)
        .Include(p => p.CreatedBy)
        .Include(p => p.ClosedBy);

    // Like FindOpenOnUnitAsync, the unit and the status are part of the WHERE clause (#42).
    public Task<List<Problem>> ListOpenOnUnitAsync(Unit unit, CancellationToken cancellationToken) =>
        WithDetails()
            .Where(p => p.Status == ProblemStatus.Open)
            .Where(OnUnit(unit))
            .ToListAsync(cancellationToken);
}
