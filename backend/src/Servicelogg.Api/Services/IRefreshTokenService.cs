namespace Servicelogg.Api.Services;

// The refresh tokens of a login form a chain: each refresh replaces the token with a new one in the same chain.
public interface IRefreshTokenService
{
    // Starts a new chain for the user and returns its first token. Only its hash is stored.
    Task<string> IssueAsync(string userId);

    // Replaces the token with the next one in its chain. Null when the token is unknown, expired, used or revoked,
    // whatever the reason, so that the answer does not tell why. A used or revoked token revokes the chain, also when
    // the call is cancelled after the rotation has found it.
    Task<RotatedRefreshToken?> RotateAsync(string refreshToken, CancellationToken cancellationToken);

    // Revokes the token's chain. An unknown token changes nothing. The cancellation can stop the reading of the token,
    // but not the revocation.
    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken);
}
