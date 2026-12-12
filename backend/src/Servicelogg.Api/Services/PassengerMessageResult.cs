using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public enum PassengerMessageOutcome
{
    Done,
    NotFound,
    Conflict,
}

// What a change to the messages led to. The controller turns the outcome into a status code: 201, 200 or 204, 404 for a
// departure on another ship or a message that is not on the departure, and 409 for a departure that is not current.
public sealed record PassengerMessageResult(PassengerMessageOutcome Outcome, PassengerMessageDto? Message = null)
{
    public static readonly PassengerMessageResult NotFound = new(PassengerMessageOutcome.NotFound);

    public static readonly PassengerMessageResult Conflict = new(PassengerMessageOutcome.Conflict);

    public static PassengerMessageResult Done(PassengerMessageDto? message = null) =>
        new(PassengerMessageOutcome.Done, message);
}
