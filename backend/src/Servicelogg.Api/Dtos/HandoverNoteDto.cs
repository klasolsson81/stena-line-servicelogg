using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// No user id: the author is shown by the display name (docs/06, DTO:er).
public record HandoverNoteDto(Guid Id, string Text, string AuthorName, DateTimeOffset CreatedAt)
{
    // The note must come with its author, as the repository loads it.
    public static HandoverNoteDto From(HandoverNote note) =>
        new(note.Id, note.Text, note.CreatedBy.DisplayName, note.CreatedAt);
}
