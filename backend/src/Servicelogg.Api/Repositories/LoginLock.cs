using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Servicelogg.Api.Data;

namespace Servicelogg.Api.Repositories;

// A PostgreSQL advisory lock with two keys: this number, which tells the logins' locks from any other lock with two
// keys, and the hash of the e-mail.
public class LoginLock(AppDbContext db) : ILoginLock
{
    private const int LoginLockSpace = 1;

    // Does not wait for the lock: a login that waited would hold a database connection meanwhile, and a burst of
    // attempts could use up the connection pool.
    public async Task<IDbContextTransaction?> TryBeginAsync(string normalizedEmail)
    {
        // EF Core would set a savepoint around each save in the transaction. A failed save fails the whole login, so
        // the savepoints would only add two round trips to a wrong password.
        db.Database.AutoSavepointsEnabled = false;
        var transaction = await db.Database.BeginTransactionAsync();
        var locked = await db.Database
            .SqlQuery<bool>(
                $"SELECT pg_try_advisory_xact_lock({LoginLockSpace}, hashtext({normalizedEmail})) AS \"Value\"")
            .SingleAsync();
        if (locked)
        {
            return transaction;
        }

        await transaction.DisposeAsync();
        return null;
    }
}
