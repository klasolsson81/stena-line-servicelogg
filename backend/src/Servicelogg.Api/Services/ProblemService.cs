using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class ProblemService(IProblemRepository problems, IDepartureRepository departures, TimeProvider timeProvider)
    : IProblemService
{
    public Task<ProblemDto?> CreateAsync(
        CurrentUser user, CreateProblemRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<ProblemDto?> GetAsync(CurrentUser user, Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
