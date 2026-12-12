using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public interface IPassengerMessageRepository
{
    void Add(PassengerMessage message);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    // The message with its author and the one who changed it, or null when there is none.
    Task<PassengerMessage?> FindAsync(Guid id, CancellationToken cancellationToken);

    // The message, tracked so that it can be changed, or null when the departure has no message with the id. The
    // departure is part of the query.
    Task<PassengerMessage?> FindOnDepartureToChangeAsync(
        Guid id, int departureId, CancellationToken cancellationToken);

    // Every message on the departures, hidden ones too, with their authors, the newest first.
    Task<IReadOnlyList<PassengerMessage>> ListForDeparturesAsync(
        IReadOnlyCollection<int> departureIds, CancellationToken cancellationToken);
}
