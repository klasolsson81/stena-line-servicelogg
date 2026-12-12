using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public enum ProblemOutcome
{
    Done,
    NotFound,
    Forbidden,
}

// Stub so that the tests of US-1.3 compile.
public sealed record ProblemResult(ProblemOutcome Outcome, ProblemDto? Problem = null);
