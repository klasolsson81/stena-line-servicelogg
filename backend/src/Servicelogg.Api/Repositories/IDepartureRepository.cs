namespace Servicelogg.Api.Repositories;

public interface IDepartureRepository
{
    // The ship's current departure: its first departure that has not arrived at the time now (KF-11). Null when the
    // seeded departures have run out.
    Task<int?> FindCurrentIdAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken);
}
