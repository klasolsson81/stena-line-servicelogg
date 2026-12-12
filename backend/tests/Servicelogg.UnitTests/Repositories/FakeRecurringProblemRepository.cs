using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// The ships that exist and their problems in a list, with the time that the service asked from.
public class FakeRecurringProblemRepository : IRecurringProblemRepository
{
    public HashSet<int> Ships { get; } = [];

    public List<Problem> Problems { get; } = [];

    public DateTimeOffset? AskedSince { get; private set; }

    public Task<bool> ShipExistsAsync(int shipId, CancellationToken cancellationToken) =>
        Task.FromResult(Ships.Contains(shipId));

    public Task<List<ProblemOccurrence>> ListOnShipSinceAsync(
        int shipId, DateTimeOffset since, CancellationToken cancellationToken)
    {
        AskedSince = since;
        return Task.FromResult(Problems
            .Where(p => p.ShipId == shipId && p.CreatedAt >= since)
            .Select(p => new ProblemOccurrence(p.Id, p.Category, p.Location, p.Status, p.CreatedAt))
            .ToList());
    }
}
