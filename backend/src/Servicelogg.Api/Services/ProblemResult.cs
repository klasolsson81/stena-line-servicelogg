using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public enum ProblemOutcome
{
    Done,
    NotFound,
    Forbidden,
    Conflict,
}

// What a change to a problem led to. The controller turns the outcome into a status code: 200 with the problem,
// 404 or 403.
public sealed record ProblemResult(ProblemOutcome Outcome, ProblemDto? Problem = null)
{
    public static readonly ProblemResult NotFound = new(ProblemOutcome.NotFound);

    public static readonly ProblemResult Forbidden = new(ProblemOutcome.Forbidden);

    public static ProblemResult Done(ProblemDto problem) => new(ProblemOutcome.Done, problem);
}
