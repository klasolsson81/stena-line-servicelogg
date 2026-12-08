using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

public sealed record CreateProblemRequest
{
    public ProblemCategory? Category { get; init; }

    public string? Location { get; init; }

    public ProblemSeverity? Severity { get; init; }

    public string? Description { get; init; }
}
