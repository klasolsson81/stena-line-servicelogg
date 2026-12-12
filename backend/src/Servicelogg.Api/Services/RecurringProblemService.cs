using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class RecurringProblemService(IRecurringProblemRepository problems, TimeProvider timeProvider)
    : IRecurringProblemService
{
    // The days back from now that the problems are counted in (KF-4, 30 nov 6).
    private static readonly TimeSpan Window = TimeSpan.FromDays(30);

    public async Task<IReadOnlyList<RecurringProblemDto>?> GetTopFiveAsync(
        int shipId, CancellationToken cancellationToken)
    {
        if (!await problems.ShipExistsAsync(shipId, cancellationToken))
        {
            return null;
        }

        var inWindow = await problems.ListOnShipSinceAsync(
            shipId, timeProvider.GetUtcNow() - Window, cancellationToken);
        return RecurringProblemRanking.TopFive(inWindow);
    }
}
