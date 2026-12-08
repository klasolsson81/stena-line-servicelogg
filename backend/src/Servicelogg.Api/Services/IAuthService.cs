using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IAuthService
{
    // Null when the login fails, whatever the reason, so that the answer does not tell why.
    Task<TokenResponse?> LoginAsync(string email, string password);

    // A new pair for a refresh token that can be used. Null otherwise, whatever the reason.
    Task<TokenResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    // Ends the login that the refresh token belongs to. An unknown token changes nothing.
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
}
