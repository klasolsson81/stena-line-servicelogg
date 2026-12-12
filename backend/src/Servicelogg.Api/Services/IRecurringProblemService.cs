using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IRecurringProblemService
{
    // Null when the ship does not exist. A ship without recurring problems gives an empty list.
    Task<IReadOnlyList<RecurringProblemDto>?> GetTopFiveAsync(int shipId, CancellationToken cancellationToken);
}
