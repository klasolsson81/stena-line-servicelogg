namespace Servicelogg.Api.Services;

// The lifetime is in appsettings.json. It is no secret.
public class RefreshTokenOptions
{
    public const string SectionName = "RefreshToken";

    // How long a chain lives after the login. A token from a rotation expires when the token it replaces expires.
    public TimeSpan Lifetime { get; set; }
}
