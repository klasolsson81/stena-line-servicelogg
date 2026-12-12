using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

// What the measures read (docs/06, Mätvärden). Apart from IProblemRepository, which serves one unit at a time: the
// measures follow up the whole route.
public interface IMetricsRepository
{
    // Every problem logged at or after since, open or closed and on any unit. Without the names and people that
    // ProblemDto shows.
    Task<List<Problem>> ListProblemsCreatedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);
}
