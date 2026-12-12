using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;

namespace Servicelogg.Api.Repositories;

public class RecurringProblemRepository(AppDbContext db) : IRecurringProblemRepository
{
    public Task<bool> ShipExistsAsync(int shipId, CancellationToken cancellationToken) =>
        db.Ships.AnyAsync(ship => ship.Id == shipId, cancellationToken);

    // Only the ship's own problems: a terminal's id is also a ship's id, so the terminal column is not compared.
    public Task<List<ProblemOccurrence>> ListOnShipSinceAsync(
        int shipId, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.Problems
            .AsNoTracking()
            .Where(problem => problem.ShipId == shipId && problem.CreatedAt >= since)
            .Select(problem => new ProblemOccurrence(
                problem.Id, problem.Category, problem.Location, problem.Status, problem.CreatedAt))
            .ToListAsync(cancellationToken);
}
