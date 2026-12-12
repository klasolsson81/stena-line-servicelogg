using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// The current departure of each ship, with the time the service asked at and how many times it asked.
public class FakeDepartureRepository : IDepartureRepository
{
    public Dictionary<int, int> CurrentByShip { get; } = [];

    public DateTimeOffset? AskedAt { get; private set; }

    public int Asks { get; private set; }

    public Task<int?> FindCurrentIdAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        AskedAt = now;
        Asks++;
        return Task.FromResult(CurrentByShip.TryGetValue(shipId, out var id) ? id : (int?)null);
    }

    public async Task<Departure?> FindCurrentAsync(
        int shipId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await FindCurrentIdAsync(shipId, now, cancellationToken) is { } id
            ? new Departure
            {
                Id = id,
                Code = $"AVG-{id}",
                FromTerminal = new Terminal { Name = "Terminal Göteborg" },
                ToTerminal = new Terminal { Name = "Terminal Frederikshavn" },
            }
            : null;

    // The ships of the current departures.
    public Task<int?> FindShipIdAsync(int departureId, CancellationToken cancellationToken) =>
        Task.FromResult(CurrentByShip.Where(pair => pair.Value == departureId).Select(pair => (int?)pair.Key)
            .FirstOrDefault());

    // Only the current departure, since the fake knows no others.
    public async Task<IReadOnlyList<Departure>> ListCurrentDayAsync(
        int shipId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await FindCurrentAsync(shipId, now, cancellationToken) is { } current ? [current] : [];
}
