namespace Servicelogg.Api.Setup;

// One limit in appsettings.json, under RateLimit:<name>. The values are no secret.
public class RateLimitOptions
{
    // The calls that one client may make to the endpoints of the policy together in one window.
    public int PermitLimit { get; set; }

    public TimeSpan Window { get; set; }
}
