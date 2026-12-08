namespace Servicelogg.Api.Domain;

public class PassengerMessage
{
    public Guid Id { get; set; }

    public int DepartureId { get; set; }
    public Departure Departure { get; set; } = null!;

    public required string Text { get; set; }
    public bool IsHidden { get; set; }

    public required string CreatedById { get; set; }
    public AppUser CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }

    public string? ChangedById { get; set; }
    public AppUser? ChangedBy { get; set; }
    public DateTimeOffset? ChangedAt { get; set; }
}
