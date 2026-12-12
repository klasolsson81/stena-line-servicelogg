using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class MetricsRepository(AppDbContext db) : IMetricsRepository
{
    public Task<List<Problem>> ListProblemsCreatedSinceAsync(
        DateTimeOffset since, CancellationToken cancellationToken) =>
        db.Problems.AsNoTracking().Where(p => p.CreatedAt >= since).ToListAsync(cancellationToken);

    public Task<List<Problem>> ListShipProblemsCreatedBetweenAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        db.Problems.AsNoTracking()
            .Where(p => p.ShipId != null && p.CreatedAt >= from && p.CreatedAt < to)
            .ToListAsync(cancellationToken);
}
