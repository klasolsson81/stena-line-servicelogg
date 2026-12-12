using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// No user ids, no e-mail addresses: the people are shown by their display names (docs/06, DTO:er). CanEdit tells
// whether the user who asked may change the problem, so that V-4 can make the form read-only (US-1.3).
public record ProblemDto(
    Guid Id,
    UnitType UnitType,
    int UnitId,
    string UnitName,
    DepartureRefDto? ReportedDeparture,
    DepartureRefDto? ResolvedDeparture,
    ProblemCategory Category,
    string Location,
    ProblemSeverity Severity,
    string Description,
    ProblemStatus Status,
    string? ClosingNote,
    string? AssigneeName,
    string CreatedByName,
    DateTimeOffset CreatedAt,
    string? ClosedByName,
    DateTimeOffset? ClosedAt,
    bool CanEdit)
{
    // The problem must come with its unit, departures and people, as the repository loads it.
    public static ProblemDto From(Problem problem, bool canEdit) => new(
        problem.Id,
        problem.Ship is null ? UnitType.Terminal : UnitType.Ship,
        problem.Ship?.Id ?? problem.Terminal!.Id,
        problem.Ship?.Name ?? problem.Terminal!.Name,
        RefOf(problem.ReportedDeparture),
        RefOf(problem.ResolvedDeparture),
        problem.Category,
        problem.Location,
        problem.Severity,
        problem.Description,
        problem.Status,
        problem.ClosingNote,
        problem.AssigneeName,
        problem.CreatedBy.DisplayName,
        problem.CreatedAt,
        problem.ClosedBy?.DisplayName,
        problem.ClosedAt,
        canEdit);

    private static DepartureRefDto? RefOf(Departure? departure) => departure is null
        ? null
        : new(
            departure.Id, departure.Code, departure.FromTerminal.Name, departure.ToTerminal.Name, departure.DepartsAt);
}
