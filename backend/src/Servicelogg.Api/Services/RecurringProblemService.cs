using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class RecurringProblemService(IRecurringProblemRepository problems, TimeProvider timeProvider)
    : IRecurringProblemService
{
    public Task<IReadOnlyList<RecurringProblemDto>?> GetTopFiveAsync(
        int shipId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RecurringProblemDto>?>(null);
}
