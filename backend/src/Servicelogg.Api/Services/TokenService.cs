using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

public class TokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenService
{
    public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);

    private readonly JsonWebTokenHandler handler = new();

    public AccessToken CreateAccessToken(AppUser user, string role)
    {
        // A JWT has its times in whole seconds. Cutting now to a whole second makes expiresAt the same moment as exp.
        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(timeProvider.GetUtcNow().ToUnixTimeSeconds());
        var expiresAt = issuedAt + AccessTokenLifetime;
        var jwt = options.Value;

        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Claims = ClaimsFor(user, role),
            IssuedAt = issuedAt.UtcDateTime,
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });

        return new AccessToken(token, expiresAt);
    }

    // The payload is signed but not encrypted, so anyone with the token can read it. It therefore holds only what the
    // API needs to decide access: no e-mail, no name and no secrets.
    private static Dictionary<string, object> ClaimsFor(AppUser user, string role)
    {
        var claims = new Dictionary<string, object>
        {
            [TokenClaims.Subject] = user.Id,
            [TokenClaims.Role] = role,
        };

        if (user.ShipId is { } shipId)
        {
            claims[TokenClaims.UnitType] = TokenClaims.Ship;
            claims[TokenClaims.UnitId] = shipId;
        }
        else if (user.TerminalId is { } terminalId)
        {
            claims[TokenClaims.UnitType] = TokenClaims.Terminal;
            claims[TokenClaims.UnitId] = terminalId;
        }

        return claims;
    }
}
