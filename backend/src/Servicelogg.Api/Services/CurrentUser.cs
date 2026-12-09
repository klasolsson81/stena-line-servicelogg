using System.Globalization;
using System.Security.Claims;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

// The user who calls, read from the claims of the token that JwtBearer has verified, never from the request (#42).
// A route manager has no unit.
public sealed record CurrentUser(string Id, string Role, Unit? Unit)
{
    // Only the claims as TokenService writes them count: one id, one known role, and for a unit one type and one id.
    // The policies read the user here too, so a token that gets through a policy can always be read in a service.
    public static CurrentUser? Read(ClaimsPrincipal principal) =>
        Single(principal, TokenClaims.Subject) is { Length: > 0 } id
        && Single(principal, TokenClaims.Role) is { } role && Roles.All.Contains(role)
            ? new CurrentUser(id, role, UnitOf(principal))
            : null;

    public static CurrentUser From(ClaimsPrincipal principal) =>
        Read(principal) ?? throw new InvalidOperationException("The policies let in only a user that Read can read.");

    // Anything else than one known type and one positive id gives no unit, and no unit's data.
    private static Unit? UnitOf(ClaimsPrincipal principal)
    {
        UnitType? type = Single(principal, TokenClaims.UnitType) switch
        {
            TokenClaims.Ship => UnitType.Ship,
            TokenClaims.Terminal => UnitType.Terminal,
            _ => null,
        };
        var hasId = int.TryParse(
            Single(principal, TokenClaims.UnitId), NumberStyles.None, CultureInfo.InvariantCulture, out var id);

        return type is { } unitType && hasId && id > 0 ? new Unit(unitType, id) : null;
    }

    // The claim's value when the token has the claim exactly once, since two values do not say which one is meant.
    private static string? Single(ClaimsPrincipal principal, string claim) =>
        principal.FindAll(claim).ToArray() is [var only] ? only.Value : null;
}
