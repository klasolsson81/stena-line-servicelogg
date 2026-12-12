using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IHandoverNoteService
{
    // Saves a new note for the unit in the token. Older notes stay.
    Task<HandoverNoteDto> CreateAsync(
        CurrentUser user, CreateHandoverNoteRequest request, CancellationToken cancellationToken);

    Task<LatestHandoverNote> GetLatestAsync(Unit unit, CancellationToken cancellationToken);
}

// The answer to "what is the unit's latest note": a note, no note yet (204), or no such unit (404).
public sealed record LatestHandoverNote(bool UnitExists, HandoverNoteDto? Note);
