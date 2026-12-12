using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// One recurring combination of category and location on a ship (docs/06, DTO:er). ProblemIds lead to
// GET /api/problems/{id}, the newest first.
public record RecurringProblemDto(
    ProblemCategory Category,
    string Location,
    int Count,
    int OpenCount,
    DateTimeOffset LastReportedAt,
    IReadOnlyList<Guid> ProblemIds);
