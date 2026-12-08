using Microsoft.AspNetCore.Identity;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

// UserManager works as the repository for users. Its methods take no CancellationToken, so neither does the login.
public class AuthService(
    UserManager<AppUser> userManager, PasswordVerifier passwordVerifier, ITokenService tokenService) : IAuthService
{
    public async Task<TokenResponse?> LoginAsync(string email, string password)
    {
        var user = await userManager.FindByEmailAsync(email);

        // Checked before anything else, so that every attempt checks the password once: an unknown e-mail, a locked
        // account and a wrong password take as long as a right one.
        var passwordMatches = passwordVerifier.Matches(user, password);

        // Read from the database after the password check, before the count is reset and a token is issued: failures
        // at the same time may have locked the account while the password was checked.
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
        var roles = await userManager.GetRolesAsync(user);
        var token = tokenService.CreateAccessToken(user, roles.Single());
        return new TokenResponse(token.Token, token.ExpiresAt);
    }
}
