using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

// The shift leader on a ship and the passenger messages of the ship's departures (US-3.3). The ShipShiftLeader policy
// has let only that role in, so every method can read the ship from the token.
public interface IPassengerMessageService
{
    Task<IReadOnlyList<ShipDepartureDto>> GetDeparturesAsync(CurrentUser user, CancellationToken cancellationToken);

    Task<PassengerMessageResult> CreateAsync(
        CurrentUser user, int departureId, CreatePassengerMessageRequest request, CancellationToken cancellationToken);

    Task<PassengerMessageResult> UpdateAsync(
        CurrentUser user,
        int departureId,
        Guid messageId,
        UpdatePassengerMessageRequest request,
        CancellationToken cancellationToken);

    Task<PassengerMessageResult> HideAsync(
        CurrentUser user, int departureId, Guid messageId, CancellationToken cancellationToken);
}
