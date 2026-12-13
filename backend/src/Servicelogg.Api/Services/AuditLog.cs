namespace Servicelogg.Api.Services;

public enum ProblemAction
{
    Read,
    Correct,
    Close,
    Assign,
}

// Who did what to which problem, and when, for what the database does not keep: who corrected a problem, who assigned
// it and who tried to reach a problem outside what they may see (MB-8, the threat model's G-1 Repudiation). A line has the user's id
// (sub), the problem's id and the time, never a password, a token, a name, an e-mail or the problem's text.
public sealed class AuditLog(ILogger<AuditLog> logger, TimeProvider timeProvider)
{
    // The same 404 is given for a problem that does not exist, so the line cannot tell them apart either.
    public void ProblemNotFound(CurrentUser user, ProblemAction action, Guid problemId) =>
        logger.LogWarning(
            "User {UserId} tried to {Action} problem {ProblemId}, which does not exist or is outside what the user "
            + "may see, at {Time:O}",
            user.Id, action.ToString().ToLowerInvariant(), problemId, timeProvider.GetUtcNow());

    public void ProblemCorrected(CurrentUser user, Guid problemId) =>
        logger.LogInformation(
            "User {UserId} corrected problem {ProblemId} at {Time:O}", user.Id, problemId, timeProvider.GetUtcNow());

    // The name of the one assigned is free text and may be a person's, so it is not written.
    public void ProblemAssigned(CurrentUser user, Guid problemId) =>
        logger.LogInformation(
            "User {UserId} assigned problem {ProblemId} at {Time:O}", user.Id, problemId, timeProvider.GetUtcNow());
}
