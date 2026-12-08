namespace Servicelogg.Api.Domain;

public class HandoverNote
{
    public Guid Id { get; set; }

    public int? ShipId { get; set; }
    public Ship? Ship { get; set; }

    public int? TerminalId { get; set; }
    public Terminal? Terminal { get; set; }

    public required string Text { get; set; }

    public required string CreatedById { get; set; }
    public AppUser CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
}
