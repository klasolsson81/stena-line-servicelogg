using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

// Only the text, with the same rules when a message is published (CreatePassengerMessageRequest) and when it is edited
// (UpdatePassengerMessageRequest). The departure comes from the path, and the author, the times and whether the message
// is hidden are set by the server, so a field like departureId or isHidden in the JSON is ignored (MB-2.3).
public abstract record PassengerMessageRequest
{
    // The text is trimmed when the JSON is read, so the length is checked without the spaces around it, and a text of
    // only spaces is empty and fails [Required] (AK-3.3.3). Apart from the trim it is stored and returned as it is, and
    // never read as HTML (MB-5). PostgreSQL refuses NUL in text (MB-6.3).
    [Required, StringLength(200), NoControlCharacters]
    public string? Text { get; init => field = value?.Trim(); }
}

public sealed record CreatePassengerMessageRequest : PassengerMessageRequest;

public sealed record UpdatePassengerMessageRequest : PassengerMessageRequest;
