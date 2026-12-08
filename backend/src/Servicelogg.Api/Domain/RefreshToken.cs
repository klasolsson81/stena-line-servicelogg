namespace Servicelogg.Api.Domain;

public class RefreshToken
{
    public Guid Id { get; set; }

    public required string UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public required string TokenHash { get; set; }
    public Guid FamilyId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
