using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// A departure on the public page. Nothing about the staff (docs/06, DTO:er).
public record PublicDepartureDto(
    int Id, string ShipName, string From, string To, DateTimeOffset DepartsAt, DateTimeOffset ArrivesAt)
{
    // The departure must come with its ship and terminals.
    public static PublicDepartureDto Of(Departure departure) => new(
        departure.Id,
        departure.Ship.Name,
        departure.FromTerminal.Name,
        departure.ToTerminal.Name,
        departure.DepartsAt,
        departure.ArrivesAt);
}

// The departure with the messages that are not hidden, the newest first.
public record PublicDepartureDetailDto(
    int Id,
    string ShipName,
    string From,
    string To,
    DateTimeOffset DepartsAt,
    DateTimeOffset ArrivesAt,
    IReadOnlyList<PublicMessageDto> Messages)
{
    public static PublicDepartureDetailDto Of(Departure departure, IEnumerable<PassengerMessage> visibleMessages) =>
        new(
            departure.Id,
            departure.Ship.Name,
            departure.FromTerminal.Name,
            departure.ToTerminal.Name,
            departure.DepartsAt,
            departure.ArrivesAt,
            [.. visibleMessages.Select(PublicMessageDto.Of)]);
}

// Only the text and when it was published: no id, no author and nobody who changed it. The text is a JSON string, as the
// shift leader wrote it, and is never read as HTML (MB-5.1).
public record PublicMessageDto(string Text, DateTimeOffset PublishedAt)
{
    public static PublicMessageDto Of(PassengerMessage message) => new(message.Text, message.CreatedAt);
}
