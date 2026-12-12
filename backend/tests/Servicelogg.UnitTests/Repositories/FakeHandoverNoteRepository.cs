using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// The notes in a list. A note that is added gets an id when it is saved, and a note that is found comes with a
// made-up author name, as the repository loads it from the database.
public class FakeHandoverNoteRepository : IHandoverNoteRepository
{
    private readonly List<HandoverNote> added = [];

    public List<HandoverNote> Saved { get; } = [];

    // The units that exist. A unit that is not in the list is unknown.
    public List<Unit> Units { get; } = [];

    public void Add(HandoverNote note) => added.Add(note);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        foreach (var note in added)
        {
            note.Id = Guid.NewGuid();
            Saved.Add(note);
        }

        added.Clear();
        return Task.CompletedTask;
    }

    public Task<HandoverNote?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(WithAuthor(Saved.SingleOrDefault(n => n.Id == id)));

    public Task<HandoverNote?> FindLatestAsync(Unit unit, CancellationToken cancellationToken) =>
        Task.FromResult(WithAuthor(Saved
            .Where(n => (unit.Type == UnitType.Ship ? n.ShipId : n.TerminalId) == unit.Id)
            .OrderByDescending(n => n.CreatedAt)
            .FirstOrDefault()));

    public Task<bool> UnitExistsAsync(Unit unit, CancellationToken cancellationToken) =>
        Task.FromResult(Units.Contains(unit));

    private static HandoverNote? WithAuthor(HandoverNote? note)
    {
        note?.CreatedBy = new AppUser { Id = note.CreatedById, DisplayName = $"Namn på {note.CreatedById}" };
        return note;
    }
}
