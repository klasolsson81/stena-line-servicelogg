using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// Only for the shift leader on the ship, never on the public page. No user ids: the author and the one who last changed
// or hid the message are shown by their display names (docs/06, DTO:er).
public record PassengerMessageDto(
    Guid Id,
    int DepartureId,
    string Text,
    bool IsHidden,
    string AuthorName,
    DateTimeOffset CreatedAt,
    string? ChangedByName,
    DateTimeOffset? ChangedAt)
{
    // The message must come with its author and the one who changed it, as the repository loads it.
    public static PassengerMessageDto From(PassengerMessage message) => new(
        message.Id,
        message.DepartureId,
        message.Text,
        message.IsHidden,
        message.CreatedBy.DisplayName,
        message.CreatedAt,
        message.ChangedBy?.DisplayName,
        message.ChangedAt);
}
