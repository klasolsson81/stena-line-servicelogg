using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// A departure of the ship in the token, for V-9. Messages are written only on the one that is current.
public record ShipDepartureDto(
    int Id,
    string Code,
    string From,
    string To,
    DateTimeOffset DepartsAt,
    DateTimeOffset ArrivesAt,
    bool IsCurrent,
    IReadOnlyList<PassengerMessageDto> Messages)
{
    // The departure must come with its terminals.
    public static ShipDepartureDto Of(Departure departure, bool isCurrent, IReadOnlyList<PassengerMessageDto> messages) =>
        new(
            departure.Id,
            departure.Code,
            departure.FromTerminal.Name,
            departure.ToTerminal.Name,
            departure.DepartsAt,
            departure.ArrivesAt,
            isCurrent,
            messages);
}
