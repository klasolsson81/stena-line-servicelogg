using System.Globalization;
using System.Security.Claims;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

// The user who calls, read from the claims of the token that JwtBearer has verified, never from the request (#42).
// A route manager has no unit.
public sealed record CurrentUser(string Id, string Role, Unit? Unit)
{
    public static CurrentUser From(ClaimsPrincipal principal) => new(
        Required(principal, TokenClaims.Subject),
        Required(principal, TokenClaims.Role),
        UnitOf(principal));

    private static string Required(ClaimsPrincipal principal, string claim) =>
        principal.FindFirstValue(claim)
        ?? throw new InvalidOperationException($"The verified token has no {claim} claim.");

    // Only the exact values that TokenService writes count. Anything else gives no unit, and no unit's data.
    private static Unit? UnitOf(ClaimsPrincipal principal)
    {
        UnitType? type = principal.FindFirstValue(TokenClaims.UnitType) switch
        {
            TokenClaims.Ship => UnitType.Ship,
            TokenClaims.Terminal => UnitType.Terminal,
            _ => null,
        };
        var hasId = int.TryParse(
            principal.FindFirstValue(TokenClaims.UnitId), NumberStyles.None, CultureInfo.InvariantCulture, out var id);

        return type is { } unitType && hasId ? new Unit(unitType, id) : null;
    }
}
