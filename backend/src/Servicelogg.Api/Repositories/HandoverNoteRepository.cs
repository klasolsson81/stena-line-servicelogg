using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class HandoverNoteRepository(AppDbContext db) : IHandoverNoteRepository
{
    public void Add(HandoverNote note) => db.HandoverNotes.Add(note);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public Task<HandoverNote?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        WithAuthor().FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    // The unit is part of the WHERE clause, so a note on another unit is never read (#42). The id breaks a tie between
    // two notes with the same time, so the answer is the same each time.
    public Task<HandoverNote?> FindLatestAsync(Unit unit, CancellationToken cancellationToken) =>
        WithAuthor()
            .Where(unit.Type == UnitType.Ship ? n => n.ShipId == unit.Id : n => n.TerminalId == unit.Id)
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> UnitExistsAsync(Unit unit, CancellationToken cancellationToken) => unit.Type == UnitType.Ship
        ? db.Ships.AnyAsync(s => s.Id == unit.Id, cancellationToken)
        : db.Terminals.AnyAsync(t => t.Id == unit.Id, cancellationToken);

    private IQueryable<HandoverNote> WithAuthor() => db.HandoverNotes.AsNoTracking().Include(n => n.CreatedBy);
}
