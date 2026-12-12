using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

public class RefreshTokenServiceTests
{
    private const string UserId = "malin-lind";

    // 08:00 in Stockholm.
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 7, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private readonly FakeTimeProvider time = new(Now);
    private readonly FakeRefreshTokenRepository repository = new();
    private readonly RefreshTokenService refreshTokens;

    public RefreshTokenServiceTests()
    {
        var options = Options.Create(new RefreshTokenOptions { Lifetime = Lifetime });
        refreshTokens = new RefreshTokenService(repository, options, time);
    }

    [Fact]
    public async Task Issue_gives_32_random_bytes_and_stores_only_the_SHA256_hash_of_the_token()
    {
        var token = await refreshTokens.IssueAsync(UserId);

        Assert.Equal(32, Base64Url.DecodeFromChars(token).Length);
        var stored = Assert.Single(repository.Tokens);
        Assert.Equal(Sha256Hex(token), stored.TokenHash);
        Assert.Equal(UserId, stored.UserId);
    }

    [Fact]
    public async Task Each_issue_starts_a_new_chain_that_expires_after_the_lifetime()
    {
        await refreshTokens.IssueAsync(UserId);
        await refreshTokens.IssueAsync(UserId);

        Assert.All(repository.Tokens, token =>
        {
            Assert.Equal(Now, token.CreatedAt);
            Assert.Equal(Now + Lifetime, token.ExpiresAt);
            Assert.Null(token.UsedAt);
            Assert.Null(token.RevokedAt);
        });
        Assert.Distinct(repository.Tokens.Select(token => token.FamilyId));
    }

    [Fact]
    public async Task A_rotation_marks_the_token_as_used_and_its_successor_expires_with_it_in_the_same_chain()
    {
        var token = await refreshTokens.IssueAsync(UserId);
        time.Advance(TimeSpan.FromDays(2));

        var rotated = await refreshTokens.RotateAsync(token, TestContext.Current.CancellationToken);

        Assert.NotNull(rotated);
        Assert.Equal(UserId, rotated.UserId);
        var used = Stored(token);
        var successor = Stored(rotated.RefreshToken);
        Assert.Equal(time.GetUtcNow(), used.UsedAt);
        Assert.Equal(used.FamilyId, successor.FamilyId);
        Assert.Equal(UserId, successor.UserId);
        Assert.Equal(time.GetUtcNow(), successor.CreatedAt);
        Assert.Equal(Now + Lifetime, successor.ExpiresAt);
        Assert.Null(successor.UsedAt);
    }

    [Fact]
    public async Task A_used_token_gives_nothing_and_revokes_its_whole_chain_but_no_other()
    {
        var first = await refreshTokens.IssueAsync(UserId);
        var second = (await refreshTokens.RotateAsync(first, TestContext.Current.CancellationToken))!.RefreshToken;
        var latest = (await refreshTokens.RotateAsync(second, TestContext.Current.CancellationToken))!.RefreshToken;
        var otherLogin = await refreshTokens.IssueAsync(UserId);
        time.Advance(TimeSpan.FromMinutes(5));

        var reused = await refreshTokens.RotateAsync(first, TestContext.Current.CancellationToken);

        Assert.Null(reused);
        Assert.All([Stored(first), Stored(second), Stored(latest)], token =>
            Assert.Equal(time.GetUtcNow(), token.RevokedAt));
        Assert.Null(Stored(otherLogin).RevokedAt);
        Assert.Null(await refreshTokens.RotateAsync(latest, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_expired_token_gives_nothing_and_changes_nothing()
    {
        var token = await refreshTokens.IssueAsync(UserId);
        time.Advance(Lifetime);

        var rotated = await refreshTokens.RotateAsync(token, TestContext.Current.CancellationToken);

        Assert.Null(rotated);
        var stored = Assert.Single(repository.Tokens);
        Assert.Null(stored.UsedAt);
        Assert.Null(stored.RevokedAt);
    }

    [Fact]
    public async Task An_unknown_token_gives_nothing_and_changes_nothing()
    {
        var token = await refreshTokens.IssueAsync(UserId);

        var rotated = await refreshTokens.RotateAsync(UnknownToken(), TestContext.Current.CancellationToken);

        Assert.Null(rotated);
        Assert.Null(Stored(token).RevokedAt);
    }

    [Fact]
    public async Task Revoke_revokes_the_whole_chain_of_the_token_but_no_other()
    {
        var first = await refreshTokens.IssueAsync(UserId);
        var latest = (await refreshTokens.RotateAsync(first, TestContext.Current.CancellationToken))!.RefreshToken;
        var otherLogin = await refreshTokens.IssueAsync(UserId);

        await refreshTokens.RevokeAsync(latest, TestContext.Current.CancellationToken);

        Assert.All([Stored(first), Stored(latest)], token => Assert.Equal(Now, token.RevokedAt));
        Assert.Null(Stored(otherLogin).RevokedAt);
        Assert.Null(await refreshTokens.RotateAsync(latest, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Revoke_with_an_unknown_token_changes_nothing()
    {
        var token = await refreshTokens.IssueAsync(UserId);

        await refreshTokens.RevokeAsync(UnknownToken(), TestContext.Current.CancellationToken);

        Assert.Null(Stored(token).RevokedAt);
    }

    private RefreshToken Stored(string token) => repository.Tokens.Single(t => t.TokenHash == Sha256Hex(token));

    private static string Sha256Hex(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string UnknownToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
}
