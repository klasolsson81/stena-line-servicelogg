using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// The current departure of each ship, with the time the service asked at.
public class FakeDepartureRepository : IDepartureRepository
{
    public Dictionary<int, int> CurrentByShip { get; } = [];

    public DateTimeOffset? AskedAt { get; private set; }

    public Task<int?> FindCurrentIdAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        AskedAt = now;
        return Task.FromResult(CurrentByShip.TryGetValue(shipId, out var id) ? id : (int?)null);
    }
}
