using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IProblemService
{
    // Null when the user's ship has no current departure among the seeded departures.
    Task<ProblemDto?> CreateAsync(CurrentUser user, CreateProblemRequest request, CancellationToken cancellationToken);

    // Null when the problem does not exist or lies outside what the user may see, so that both give the same answer.
    Task<ProblemDto?> GetAsync(CurrentUser user, Guid id, CancellationToken cancellationToken);

    Task<ProblemResult> UpdateAsync(
        CurrentUser user, Guid id, UpdateProblemRequest request, CancellationToken cancellationToken);
}
