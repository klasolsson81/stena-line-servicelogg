using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public interface IRecurringProblemRepository
{
    Task<bool> ShipExistsAsync(int shipId, CancellationToken cancellationToken);

    // The ship's problems created at or after the time, open and closed, without their unit, departures or people.
    Task<List<Problem>> ListOnShipSinceAsync(int shipId, DateTimeOffset since, CancellationToken cancellationToken);
}
