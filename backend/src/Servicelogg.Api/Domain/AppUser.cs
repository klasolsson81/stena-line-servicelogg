using Microsoft.AspNetCore.Identity;

namespace Servicelogg.Api.Domain;

public class AppUser : IdentityUser
{
    public required string DisplayName { get; set; }

    public int? ShipId { get; set; }
    public Ship? Ship { get; set; }

    public int? TerminalId { get; set; }
    public Terminal? Terminal { get; set; }
}
