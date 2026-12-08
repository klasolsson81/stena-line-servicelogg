using Microsoft.AspNetCore.Identity;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

// UserManager works as the repository for users. Its methods take no CancellationToken, so the login takes none,
// and the refresh passes its own only to the refresh tokens.
public class AuthService(
    UserManager<AppUser> userManager,
    ILoginLock loginLock,
    PasswordVerifier passwordVerifier,
    ITokenService tokenService,
    IRefreshTokenService refreshTokens) : IAuthService
{
    public async Task<TokenResponse?> LoginAsync(string email, string password)
    {
        // The login reads the user, checks the password and counts the failure or starts the count over while it holds
        // the lock for the e-mail, so no other login for the e-mail can come in between.
        await using var transaction = await loginLock.TryBeginAsync(userManager.NormalizeEmail(email));
        if (transaction is null)
        {
            // Another login for the e-mail holds the lock. This one tries no password and counts nothing, but checks
            // the password against the made-up hash, so that it takes as long as the others.
            passwordVerifier.Matches(null, password);
            return null;
        }

        var user = await TryPasswordAsync(email, password);
        await transaction.CommitAsync();
        if (user is null)
        {
            return null;
        }

        // After the commit, so that the lock is held only while the password is checked and the failure counted.
        // Issuing the tokens neither reads nor changes the count.
        return await TokensForAsync(user, await refreshTokens.IssueAsync(user.Id));
    }

    public async Task<TokenResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var rotated = await refreshTokens.RotateAsync(refreshToken, cancellationToken);
        if (rotated is null)
        {
            return null;
        }

        // The user is read again, so that the new access token has the role and unit that the user has now.
        var user = await userManager.FindByIdAsync(rotated.UserId);
        return user is null ? null : await TokensForAsync(user, rotated.RefreshToken);
    }

    public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken) =>
        refreshTokens.RevokeAsync(refreshToken, cancellationToken);

    private async Task<TokenResponse> TokensForAsync(AppUser user, string refreshToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var accessToken = tokenService.CreateAccessToken(user, roles.Single());
        return new TokenResponse(accessToken.Token, accessToken.ExpiresAt, refreshToken);
    }

    // Returns the user when the password is right and the account is not locked. A wrong password on an account that
    // is not locked is counted, and a right one starts the count over.
    private async Task<AppUser?> TryPasswordAsync(string email, string password)
    {
        var user = await userManager.FindByEmailAsync(email);

        // Checked before the lockout, so that every login that holds the lock checks the password once: an unknown
        // e-mail, a locked account and a wrong password take as long as a right one.
        var passwordMatches = passwordVerifier.Matches(user, password);
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!passwordMatches)
        {
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return user;
    }
}
