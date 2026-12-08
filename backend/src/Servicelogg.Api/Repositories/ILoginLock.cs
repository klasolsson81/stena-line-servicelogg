using Microsoft.EntityFrameworkCore.Storage;

namespace Servicelogg.Api.Repositories;

// Lets the logins for an e-mail run one at a time, so that at most five passwords are tried before the account locks,
// however the attempts arrive (G-1 Spoofing).
public interface ILoginLock
{
    // Begins a transaction and takes the e-mail's lock in it, or returns null when another login holds the lock. The
    // lock is released when the transaction is committed or disposed.
    Task<IDbContextTransaction?> TryBeginAsync(string normalizedEmail);
}
