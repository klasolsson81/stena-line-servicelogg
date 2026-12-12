using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class HandoverNoteService(IHandoverNoteRepository notes, TimeProvider timeProvider) : IHandoverNoteService
{
    // The server sets everything but the text: the unit and the author from the token, and the time from the clock.
    public async Task<HandoverNoteDto> CreateAsync(
        CurrentUser user, CreateHandoverNoteRequest request, CancellationToken cancellationToken)
    {
        var unit = user.Unit
            ?? throw new InvalidOperationException("The ShiftLeader policy lets only users with a unit in.");

        // [ApiController] has validated the request, so the text is set.
        var note = new HandoverNote
        {
            ShipId = unit.Type == UnitType.Ship ? unit.Id : null,
            TerminalId = unit.Type == UnitType.Terminal ? unit.Id : null,
            Text = request.Text!,
            CreatedById = user.Id,
            CreatedAt = timeProvider.GetUtcNow(),
        };

        notes.Add(note);
        await notes.SaveChangesAsync(cancellationToken);

        var saved = await notes.FindAsync(note.Id, cancellationToken)
            ?? throw new InvalidOperationException("The note that was just saved is missing.");
        return HandoverNoteDto.From(saved);
    }

    public async Task<LatestHandoverNote> GetLatestAsync(Unit unit, CancellationToken cancellationToken)
    {
        var note = await notes.FindLatestAsync(unit, cancellationToken);
        if (note is not null)
        {
            return new LatestHandoverNote(true, HandoverNoteDto.From(note));
        }

        // Without a note, the unit decides between "no note yet" and "no such unit".
        return new LatestHandoverNote(await notes.UnitExistsAsync(unit, cancellationToken), null);
    }
}
