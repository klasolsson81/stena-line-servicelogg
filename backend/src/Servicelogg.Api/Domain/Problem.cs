namespace Servicelogg.Api.Domain;

public class Problem
{
    public Guid Id { get; set; }

    public int? ShipId { get; set; }
    public Ship? Ship { get; set; }

    public int? TerminalId { get; set; }
    public Terminal? Terminal { get; set; }

    public int? ReportedDepartureId { get; set; }
    public Departure? ReportedDeparture { get; set; }

    public int? ResolvedDepartureId { get; set; }
    public Departure? ResolvedDeparture { get; set; }

    public ProblemCategory Category { get; set; }
    public required string Location { get; set; }
    public ProblemSeverity Severity { get; set; }
    public required string Description { get; set; }
    public ProblemStatus Status { get; set; }
    public string? ClosingNote { get; set; }
    public string? AssigneeName { get; set; }

    public required string CreatedById { get; set; }
    public AppUser CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }

    public string? ClosedById { get; set; }
    public AppUser? ClosedBy { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    public void Close(
        ProblemStatus status, string closingNote, string closedById, DateTimeOffset closedAt, int? resolvedDepartureId)
    {
    }
}
