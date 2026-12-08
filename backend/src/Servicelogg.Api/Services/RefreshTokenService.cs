using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class RefreshTokenService(
    IRefreshTokenRepository repository,
    IOptions<RefreshTokenOptions> options,
    TimeProvider timeProvider) : IRefreshTokenService
{
    private const int TokenBytes = 32;

    public async Task<string> IssueAsync(string userId)
    {
        var now = timeProvider.GetUtcNow();
        var (token, stored) = NewToken(userId, Guid.NewGuid(), now, now + options.Value.Lifetime);
        await repository.AddAsync(stored);
        return token;
    }

    public async Task<RotatedRefreshToken?> RotateAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var current = await repository.FindByHashAsync(Hash(refreshToken), cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (current is null || current.ExpiresAt <= now)
        {
            return null;
        }

        // The successor expires when the token it replaces expires, so that no chain lives longer than the lifetime
        // after the login, however often it is rotated.
        var (token, successor) = NewToken(current.UserId, current.FamilyId, now, current.ExpiresAt);
        if (await repository.TryRotateAsync(current.Id, successor, now, cancellationToken))
        {
            return new RotatedRefreshToken(current.UserId, token);
        }

        // The token has been used or revoked, before it was read or by another call since. A used token that comes
        // back means that two have it, and the server cannot tell which of them is the user, so the whole chain is
        // revoked. A revoked chain stays revoked.
        await repository.RevokeFamilyAsync(current.FamilyId, now);
        return null;
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = await repository.FindByHashAsync(Hash(refreshToken), cancellationToken);
        if (token is not null)
        {
            await repository.RevokeFamilyAsync(token.FamilyId, timeProvider.GetUtcNow());
        }
    }

    // The client gets the random bytes, and the database only their hash. SHA-256 is enough without salt or slow
    // hashing, since 32 random bytes cannot be guessed the way a password can.
    private static (string Token, RefreshToken Stored) NewToken(
        string userId, Guid familyId, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        var stored = new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(token),
            FamilyId = familyId,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
        };
        return (token, stored);
    }

    private static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
