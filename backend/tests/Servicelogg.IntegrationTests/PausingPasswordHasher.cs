using Microsoft.AspNetCore.Identity;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests;

// Identity's hasher with a hook before each password check. A login has read the user when it checks the password,
// so a test can hold parallel logins there and decide in which order they reach the database.
public sealed class PausingPasswordHasher(Action<string> beforeVerify) : IPasswordHasher<AppUser>
{
    private readonly PasswordHasher<AppUser> hasher = new();

    public string HashPassword(AppUser user, string password) => hasher.HashPassword(user, password);

    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
    {
        beforeVerify(providedPassword);
        return hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
    }
}
