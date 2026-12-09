namespace Servicelogg.Api.Setup;

// The limit is in appsettings.json. It is no secret.
public class AuthRateLimitOptions
{
    public const string SectionName = "RateLimit:Auth";

    // The calls that one client may make to login, refresh and logout together in one window.
    public int PermitLimit { get; set; }

    public TimeSpan Window { get; set; }
}
