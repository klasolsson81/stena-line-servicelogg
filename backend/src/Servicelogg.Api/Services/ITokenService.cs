using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

public interface ITokenService
{
    AccessToken CreateAccessToken(AppUser user, string role);
}
