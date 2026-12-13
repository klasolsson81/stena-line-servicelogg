using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

// What the public page reads: departures and the messages that are not hidden. Nothing here writes.
public interface IPublicDepartureRepository
{
    // The departures that leave from the start up to the end, with their ships and terminals, in the order they sail.
    Task<IReadOnlyList<Departure>> ListDepartingAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    // The departure with its ship and terminals, or null when there is none.
    Task<Departure?> FindAsync(int id, CancellationToken cancellationToken);

    // The departure's messages that are not hidden, the newest first. The filter is part of the query.
    Task<IReadOnlyList<PassengerMessage>> ListVisibleMessagesAsync(int departureId, CancellationToken cancellationToken);
}
