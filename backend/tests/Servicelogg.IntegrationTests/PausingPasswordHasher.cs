using Microsoft.AspNetCore.Identity;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests;

// Identity's hasher with a hook before each password check, which gets the hash and the password. A test can hold a
// login there and decide what other logins for the same e-mail meet, and tell the account's hash from the made-up one.
public sealed class PausingPasswordHasher(Action<string, string> beforeVerify) : IPasswordHasher<AppUser>
{
    private readonly PasswordHasher<AppUser> hasher = new();

    public string HashPassword(AppUser user, string password) => hasher.HashPassword(user, password);

    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
    {
        beforeVerify(hashedPassword, providedPassword);
        return hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
    }
}
