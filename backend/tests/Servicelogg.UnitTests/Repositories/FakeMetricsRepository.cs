using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

public class FakeMetricsRepository : IMetricsRepository
{
    public List<Problem> Problems { get; } = [];

    public Task<List<Problem>> ListProblemsCreatedSinceAsync(
        DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(Problems.Where(p => p.CreatedAt >= since).ToList());
}
