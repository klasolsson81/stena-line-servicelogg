using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// Stub so that the tests of US-1.3 compile.
public sealed record UpdateProblemRequest
{
    public ProblemCategory? Category { get; init; }
    public string? Location { get; init; }
    public ProblemSeverity? Severity { get; init; }
    public string? Description { get; init; }
}
