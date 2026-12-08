using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Servicelogg.Api.Services;

// Issuer and Audience are in appsettings.json. The key is a secret: user-secrets locally, Jwt__Key in production.
public class JwtOptions
{
    public const string SectionName = "Jwt";

    // HS256 needs a key of at least 256 bits.
    public const int MinimumKeyBytes = 32;

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    public string Key { get; set; } = "";

    // A method and not a property, because ValidateDataAnnotations reads every property, also when Key is empty.
    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Key));
}
