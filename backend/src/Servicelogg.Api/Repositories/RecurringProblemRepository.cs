using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class RecurringProblemRepository(AppDbContext db) : IRecurringProblemRepository
{
    public Task<bool> ShipExistsAsync(int shipId, CancellationToken cancellationToken) =>
        db.Ships.AnyAsync(ship => ship.Id == shipId, cancellationToken);

    // Only the ship's own problems: a terminal's id is also a ship's id, so the terminal column is not compared.
    public Task<List<Problem>> ListOnShipSinceAsync(
        int shipId, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.Problems
            .AsNoTracking()
            .Where(problem => problem.ShipId == shipId && problem.CreatedAt >= since)
            .ToListAsync(cancellationToken);
}
