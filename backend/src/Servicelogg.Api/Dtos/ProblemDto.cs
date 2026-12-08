using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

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
    DateTimeOffset? ClosedAt)
{
    public static ProblemDto From(Problem problem) => throw new NotImplementedException();
}
