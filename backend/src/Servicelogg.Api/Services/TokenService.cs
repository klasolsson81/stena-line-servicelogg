using Microsoft.Extensions.Options;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

public class TokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenService
{
    public AccessToken CreateAccessToken(AppUser user, string role) => throw new NotImplementedException();
}
