using Microsoft.AspNetCore.Identity;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests;

// A spy around Identity's hasher: counts the password checks and keeps the last hash, and lets the real hasher work.
public sealed class CountingPasswordHasher : IPasswordHasher<AppUser>
{
    private readonly PasswordHasher<AppUser> hasher = new();
    private int verifyCalls;

    public int VerifyCalls => Volatile.Read(ref verifyCalls);

    public string? LastVerifiedHash { get; private set; }

    public string HashPassword(AppUser user, string password) => hasher.HashPassword(user, password);

    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
    {
        Interlocked.Increment(ref verifyCalls);
        LastVerifiedHash = hashedPassword;
        return hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
    }
}
