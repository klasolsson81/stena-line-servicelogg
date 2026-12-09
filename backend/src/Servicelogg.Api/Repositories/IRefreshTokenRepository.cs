using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

// Everything that changes a chain (FamilyId) after the login runs in the chain's lock, one change at a time, so that a
// revocation also reaches a token that a rotation adds meanwhile.
public interface IRefreshTokenRepository
{
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    // Saves the first token of a new chain. No one else knows the chain yet, so it needs no lock.
    Task AddAsync(RefreshToken token);

    // In the chain's lock: marks the token as used, if it is unused, not revoked and not expired at now, and adds its
    // successor. False when the token was not marked, and then nothing is changed.
    Task<bool> TryRotateAsync(
        Guid usedTokenId, RefreshToken successor, DateTimeOffset now, CancellationToken cancellationToken);

    // In the chain's lock: revokes every token in the chain that is not revoked yet. Takes no CancellationToken on
    // purpose: once a rotation has found the token used, or a logout has read it, the revocation does not stop because
    // the client hangs up. A client that hangs up before that changes nothing, and gets neither an answer nor a token.
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now);
}
