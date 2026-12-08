using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    // Tells the chains' locks from the logins' (LoginLock) among the locks with two keys.
    private const int FamilyLockSpace = 2;

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task AddAsync(RefreshToken token)
    {
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync();
    }

    // The lock decides the order, and the conditions in the UPDATE decide the outcome: of two rotations with the same
    // token, the second finds UsedAt set, changes no row and gets false, if its client has not hung up while it waited
    // for the lock. The cancellation reaches the wait for the lock and the UPDATE.
    public async Task<bool> TryRotateAsync(
        Guid usedTokenId, RefreshToken successor, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await BeginInFamilyLockAsync(successor.FamilyId, cancellationToken);
        var marked = await db.RefreshTokens
            .Where(t => t.Id == usedTokenId && t.UsedAt == null && t.RevokedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.UsedAt, now), cancellationToken);
        if (marked == 0)
        {
            return false;
        }

        db.RefreshTokens.Add(successor);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now)
    {
        await using var transaction = await BeginInFamilyLockAsync(familyId, CancellationToken.None);
        await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.RevokedAt, now));
        await transaction.CommitAsync();
    }

    // Without the lock, a revocation that starts while a rotation is under way waits for the row that the rotation
    // marks, but sees only the rows that existed when it started, so the successor would survive. With the lock it
    // starts after the rotation's commit. It waits for the lock, unlike LoginLock, since a rotation or revocation takes
    // a few milliseconds and hashes no password.
    private async Task<IDbContextTransaction> BeginInFamilyLockAsync(Guid familyId, CancellationToken cancellationToken)
    {
        // EF Core would set a savepoint around each save in the transaction. A failed save fails the whole rotation, so
        // the savepoints would only add two round trips while the chain's lock is held.
        db.Database.AutoSavepointsEnabled = false;
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock({FamilyLockSpace}, hashtext({familyId.ToString()}))", cancellationToken);
        return transaction;
    }
}
