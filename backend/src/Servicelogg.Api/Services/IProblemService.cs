using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IProblemService
{
    // Null when the user's ship has no current departure among the seeded departures.
    Task<ProblemDto?> CreateAsync(CurrentUser user, CreateProblemRequest request, CancellationToken cancellationToken);

    // Null when the problem does not exist or lies outside what the user may see, so that both give the same answer.
    Task<ProblemDto?> GetAsync(CurrentUser user, Guid id, CancellationToken cancellationToken);

    // The open problems on the unit that UnitChoice gave, High first (AK-1.2.1). Null when the unit does not exist.
    Task<UnitProblemsDto?> GetOpenAsync(Unit unit, CancellationToken cancellationToken);
}
