using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

// Identity's UserManager reads DateTimeOffset.UtcNow for the lockout. This one reads TimeProvider, so that the lockout
// follows the same clock as the tokens, and the tests can move it.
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
    TimeProvider timeProvider)
    : UserManager<AppUser>(
        store, optionsAccessor, passwordHasher, userValidators, passwordValidators, keyNormalizer, errors, services,
        logger)
{
    public override async Task<bool> IsLockedOutAsync(AppUser user) =>
        await GetLockoutEnabledAsync(user) && await GetLockoutEndDateAsync(user) >= timeProvider.GetUtcNow();

    // As in UserManager: the attempt that reaches the limit locks the account and starts the count over.
    public override async Task<IdentityResult> AccessFailedAsync(AppUser user)
    {
        var lockoutStore = (IUserLockoutStore<AppUser>)Store;
        var failedAttempts = await lockoutStore.IncrementAccessFailedCountAsync(user, CancellationToken);
        if (failedAttempts >= Options.Lockout.MaxFailedAccessAttempts)
        {
            var lockoutEnd = timeProvider.GetUtcNow() + Options.Lockout.DefaultLockoutTimeSpan;
            await lockoutStore.SetLockoutEndDateAsync(user, lockoutEnd, CancellationToken);
            await lockoutStore.ResetAccessFailedCountAsync(user, CancellationToken);
        }

        return await UpdateUserAsync(user);
    }
}
