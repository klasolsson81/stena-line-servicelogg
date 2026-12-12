using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public interface IDepartureRepository
{
    // The ship's current departure: its first departure that has not arrived at the time now (KF-11). Null when the
    // seeded departures have run out.
    Task<int?> FindCurrentIdAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken);

    // The same departure as FindCurrentIdAsync, with its terminals.
    Task<Departure?> FindCurrentAsync(int shipId, DateTimeOffset now, CancellationToken cancellationToken);

    // The ship that the departure belongs to, or null when there is no such departure.
    Task<int?> FindShipIdAsync(int departureId, CancellationToken cancellationToken);

    // The ship's current departure and the departures after it on the same day in Stockholm, with their terminals, in
    // the order they sail. Empty when the seeded departures have run out.
    Task<IReadOnlyList<Departure>> ListCurrentDayAsync(
        int shipId, DateTimeOffset now, CancellationToken cancellationToken);
}
