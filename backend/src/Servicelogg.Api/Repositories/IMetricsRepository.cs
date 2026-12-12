using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

// What the measures read (docs/06, Mätvärden). Apart from IProblemRepository, which serves one unit at a time: the
// measures follow up the whole route.
public interface IMetricsRepository
{
    // Every problem logged at or after since, open or closed and on any unit. The problems themselves, without the
    // units, departures and people that ProblemDto shows, since ShiftRule reads a Problem.
    Task<List<Problem>> ListProblemsCreatedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);

    // The problems on ships logged at or after from and before to, for the earlier period of M-2. The end is open, so
    // that no problem is in this period and in the one that starts at to.
    Task<List<Problem>> ListShipProblemsCreatedBetweenAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
}
