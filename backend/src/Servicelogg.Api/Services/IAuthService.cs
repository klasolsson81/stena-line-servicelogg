using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IAuthService
{
    // Null when the login fails, whatever the reason, so that the answer does not tell why.
    Task<TokenResponse?> LoginAsync(string email, string password);
}
