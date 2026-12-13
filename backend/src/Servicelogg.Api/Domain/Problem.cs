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

    // Who is responsible for the problem. Only an open problem has someone to work on it, and the status stays (US-2.4).
    public void Assign(string assigneeName)
    {
        if (Status != ProblemStatus.Open)
        {
            throw new InvalidOperationException("Only an open problem can be assigned.");
        }

        if (string.IsNullOrWhiteSpace(assigneeName))
        {
            throw new ArgumentException("An assignee has a name (AK-2.4.1).", nameof(assigneeName));
        }

        AssigneeName = assigneeName.Trim();
    }

    // Closed is archived: the problem keeps what was reported and gets the status, the note, who closed it, when and,
    // on a ship, on which departure (KF-6, US-2.1). Nothing reopens it.
    public void Close(
        ProblemStatus status, string closingNote, string closedById, DateTimeOffset closedAt, int? resolvedDepartureId)
    {
        if (Status != ProblemStatus.Open)
        {
            throw new InvalidOperationException("Only an open problem can be closed.");
        }

        if (status == ProblemStatus.Open)
        {
            throw new ArgumentException("A problem is closed as fixed or as not fixable onboard.", nameof(status));
        }

        if (string.IsNullOrWhiteSpace(closingNote))
        {
            throw new ArgumentException("A problem is not closed without a note (AK-2.1.3).", nameof(closingNote));
        }

        Status = status;
        ClosingNote = closingNote.Trim();
        ClosedById = closedById;
        ClosedAt = closedAt;
        ResolvedDepartureId = resolvedDepartureId;
    }
}
