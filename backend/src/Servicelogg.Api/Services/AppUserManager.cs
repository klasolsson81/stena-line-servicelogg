using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

// Identity's UserManager reads DateTimeOffset.UtcNow for the lockout. This one reads TimeProvider, so that the lockout
// follows the same clock as the tokens, and the tests can move it. It also holds when logins come at the same time:
// the lockout is read from the database, and a failure is counted in the database.
public class AppUserManager(
    IUserStore<AppUser> store,
    IOptions<IdentityOptions> optionsAccessor,
    IPasswordHasher<AppUser> passwordHasher,
    IEnumerable<IUserValidator<AppUser>> userValidators,
    IEnumerable<IPasswordValidator<AppUser>> passwordValidators,
    ILookupNormalizer keyNormalizer,
    IdentityErrorDescriber errors,
    IServiceProvider services,
    ILogger<UserManager<AppUser>> logger,
    TimeProvider timeProvider,
    AppDbContext db)
    : UserManager<AppUser>(
        store, optionsAccessor, passwordHasher, userValidators, passwordValidators, keyNormalizer, errors, services,
        logger)
{
    // Not from the user that was read: a failure at the same time may have locked the account after that.
    public override async Task<bool> IsLockedOutAsync(AppUser user)
    {
        var lockoutEnd = await db.Users
            .Where(u => u.Id == user.Id)
            .Select(u => u.LockoutEnd)
            .SingleAsync(CancellationToken);
        return await GetLockoutEnabledAsync(user) && lockoutEnd >= timeProvider.GetUtcNow();
    }

    // As in UserManager, the attempt that reaches the limit locks the account and starts the count over, and a failure
    // on a locked account is not counted. One UPDATE does it all, and PostgreSQL updates a row one statement at a time,
    // so failures at the same time are all counted. The new ConcurrencyStamp makes an update by Identity with a user
    // read before this one fail, instead of writing back the old count and lockout.
    public override async Task<IdentityResult> AccessFailedAsync(AppUser user)
    {
        var now = timeProvider.GetUtcNow();
        DateTimeOffset? lockoutEnd = now + Options.Lockout.DefaultLockoutTimeSpan;
        var limit = Options.Lockout.MaxFailedAccessAttempts;

        await db.Users
            .Where(u => u.Id == user.Id && (u.LockoutEnd == null || u.LockoutEnd < now))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(u => u.LockoutEnd, u => u.AccessFailedCount + 1 >= limit ? lockoutEnd : u.LockoutEnd)
                    .SetProperty(
                        u => u.AccessFailedCount, u => u.AccessFailedCount + 1 >= limit ? 0 : u.AccessFailedCount + 1)
                    .SetProperty(u => u.ConcurrencyStamp, Guid.NewGuid().ToString()),
                CancellationToken);
        return IdentityResult.Success;
    }
}
