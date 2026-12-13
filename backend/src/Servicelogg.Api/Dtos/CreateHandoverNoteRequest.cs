using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

// Only the text. The unit, the author and the time are set by the server, so a field like shipId or createdById in the
// JSON is ignored (docs/06, Inget i anropet styr avgränsningen).
public sealed record CreateHandoverNoteRequest
{
    // The text is trimmed when the JSON is read, so the length is checked without the spaces around it, and a text of
    // only spaces is empty and fails [Required].
    [Required, StringLength(1000), NoControlCharacters]
    public string? Text { get; init => field = value?.Trim(); }
}
