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
    Task<UnitProblemsDto?> GetOpenAsync(CurrentUser user, Unit unit, CancellationToken cancellationToken);

    // Not found for a problem outside what the user may see, as in GetAsync. Forbidden when the user may see the
    // problem but not change it.
    Task<ProblemResult> UpdateAsync(
        CurrentUser user, Guid id, UpdateProblemRequest request, CancellationToken cancellationToken);

    // Not found for a problem outside the open problems on the user's unit, also one that is already closed. Conflict
    // when the user's ship has no current departure to resolve the problem on.
    Task<ProblemResult> CloseAsync(
        CurrentUser user, Guid id, CloseProblemRequest request, CancellationToken cancellationToken);

    // The open problems on the user's unit with the same category and, once normalized, the same location, the oldest
    // first (UC-1.A3). Empty when there is none.
    Task<List<ProblemDto>> GetSimilarAsync(
        CurrentUser user, SimilarProblemsQuery query, CancellationToken cancellationToken);

    // Not found for a problem outside the open problems on the user's unit, also one that is already closed. The
    // status does not change (US-2.4).
    Task<ProblemResult> AssignAsync(
        CurrentUser user, Guid id, AssignProblemRequest request, CancellationToken cancellationToken);
}
