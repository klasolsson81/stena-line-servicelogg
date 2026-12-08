namespace Servicelogg.Api.Services;

// The claims that the access token carries besides iss, aud, exp, nbf and iat, as the authorization matrix needs them.
// A route manager has no unit, so the token then has neither unit_type nor unit_id.
public static class TokenClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string UnitType = "unit_type";
    public const string UnitId = "unit_id";

    // The values of unit_type.
    public const string Ship = "Ship";
    public const string Terminal = "Terminal";
}
