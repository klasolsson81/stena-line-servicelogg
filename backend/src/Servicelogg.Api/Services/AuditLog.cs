namespace Servicelogg.Api.Services;

public enum ProblemAction
{
    Read,
    Correct,
    Close,
    Assign,
}

public enum MessageAction
{
    Publish,
    Change,
    Hide,
}

// Who did what to which problem or passenger message, and when, for what the database does not keep: who corrected a
// problem, who assigned it, every change to a message and who tried to reach a problem or a message outside what they
// may see (MB-8, the threat model's G-1 Repudiation). A line has the user's id
// (sub), the problem's or the departure's and message's ids and the time, never a password, a token, a name, an e-mail
// or a text.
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

    // A message that is published has no id yet when the departure is not found, so messageId is null.
    public void MessageNotFound(CurrentUser user, MessageAction action, int departureId, Guid? messageId) =>
        logger.LogWarning(
            "User {UserId} tried to {Action} message {MessageId} on departure {DepartureId}, which does not exist or "
            + "is outside what the user may see, at {Time:O}",
            user.Id, action.ToString().ToLowerInvariant(), messageId, departureId, timeProvider.GetUtcNow());

    public void MessagePublished(CurrentUser user, int departureId, Guid messageId) =>
        LogMessage(user, "published", departureId, messageId);

    public void MessageChanged(CurrentUser user, int departureId, Guid messageId) =>
        LogMessage(user, "changed", departureId, messageId);

    // The line means that the call succeeded. A message that is already hidden gives a line too, while the database
    // keeps the one who hid it first.
    public void MessageHidden(CurrentUser user, int departureId, Guid messageId) =>
        LogMessage(user, "hid", departureId, messageId);

    private void LogMessage(CurrentUser user, string action, int departureId, Guid messageId) =>
        logger.LogInformation(
            "User {UserId} {Action} message {MessageId} on departure {DepartureId} at {Time:O}",
            user.Id, action, messageId, departureId, timeProvider.GetUtcNow());
}
