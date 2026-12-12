using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// The overview V-2 of a unit: its current departure, null in a terminal, and its open problems in the order they are
// shown, High first and the oldest first within the same severity (AK-1.2.1).
public record UnitProblemsDto(
    UnitType UnitType,
    int UnitId,
    string UnitName,
    DepartureRefDto? CurrentDeparture,
    IReadOnlyList<ProblemDto> Problems);
