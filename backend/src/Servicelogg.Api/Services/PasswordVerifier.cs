using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

// Checks a password against a hash exactly once, also when the e-mail does not exist. Then a made-up hash is used,
// so that a 401 takes as long whether the account exists or not (G-1 Information disclosure). The hasher makes that
// hash itself, because a hash in the wrong format is rejected at once and would give a faster 401.
public class PasswordVerifier(IPasswordHasher<AppUser> hasher)
{
    private static readonly AppUser UnknownUser = new() { DisplayName = "" };

    private readonly string unknownUserHash = hasher.HashPassword(UnknownUser, RandomNumberGenerator.GetHexString(32));

    public bool Matches(AppUser? user, string password) =>
        hasher.VerifyHashedPassword(user ?? UnknownUser, user?.PasswordHash ?? unknownUserHash, password)
            != PasswordVerificationResult.Failed;
}
