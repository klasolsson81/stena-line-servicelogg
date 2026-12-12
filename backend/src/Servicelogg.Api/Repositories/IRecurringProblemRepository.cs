namespace Servicelogg.Api.Repositories;

public interface IRecurringProblemRepository
{
    Task<bool> ShipExistsAsync(int shipId, CancellationToken cancellationToken);

    // The ship's problems created at or after the time, open and closed, with only what the ranking reads.
    Task<List<ProblemOccurrence>> ListOnShipSinceAsync(int shipId, DateTimeOffset since, CancellationToken cancellationToken);
}
