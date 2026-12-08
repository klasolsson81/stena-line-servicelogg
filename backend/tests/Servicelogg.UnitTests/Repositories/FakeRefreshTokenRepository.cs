using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// The repository's rules with a list in memory. There is only one call at a time here, so the chain's lock is left out.
public sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    public List<RefreshToken> Tokens { get; } = [];

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Tokens.SingleOrDefault(t => t.TokenHash == tokenHash));

    public Task AddAsync(RefreshToken token)
    {
        Add(token);
        return Task.CompletedTask;
    }

    public Task<bool> TryRotateAsync(
        Guid usedTokenId, RefreshToken successor, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var used = Tokens.Single(t => t.Id == usedTokenId);
        if (used.UsedAt is not null || used.RevokedAt is not null || used.ExpiresAt <= now)
        {
            return Task.FromResult(false);
        }

        used.UsedAt = now;
        Add(successor);
        return Task.FromResult(true);
    }

    public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now)
    {
        foreach (var token in Tokens.Where(t => t.FamilyId == familyId && t.RevokedAt is null))
        {
            token.RevokedAt = now;
        }

        return Task.CompletedTask;
    }

    // EF Core gives a new entity its Guid key when it is added.
    private void Add(RefreshToken token)
    {
        if (token.Id == Guid.Empty)
        {
            token.Id = Guid.NewGuid();
        }

        Tokens.Add(token);
    }
}
