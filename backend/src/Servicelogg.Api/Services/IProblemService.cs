using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IProblemService
{
    // Null when the user's ship has no current departure among the seeded departures.
    Task<ProblemDto?> CreateAsync(CurrentUser user, CreateProblemRequest request, CancellationToken cancellationToken);

    // Null when the problem does not exist or lies outside what the user may see, so that both give the same answer.
    Task<ProblemDto?> GetAsync(CurrentUser user, Guid id, CancellationToken cancellationToken);

    // The open problems on the unit that the user sees: the unit in the token for staff and shift leaders, whatever
    // the query says (MB-1.3), and the unit in the query for the route manager (AK-1.2.2). Null when there is no
    // such unit.
    Task<UnitProblemsDto?> GetOpenAsync(CurrentUser user, UnitQuery query, CancellationToken cancellationToken);
}
