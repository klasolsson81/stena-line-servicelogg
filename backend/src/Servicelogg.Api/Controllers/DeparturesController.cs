using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

// The policy gives 403 to staff, to the shift leader in a terminal and to the route manager before anything else is
// read, also the body (AK-3.3.4, MB-2.2).
[ApiController]
[Route("api/departures")]
[Authorize(Policy = Policies.ShipShiftLeader)]
public class DeparturesController(IPassengerMessageService messages, AuditLog auditLog) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShipDepartureDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await messages.GetDeparturesAsync(CurrentUser.From(User), cancellationToken));

    // There is no endpoint for a single message, so Location points at the public page where the message is shown.
    [HttpPost("{departureId:int}/messages")]
    public async Task<ActionResult<PassengerMessageDto>> Create(
        int departureId, CreatePassengerMessageRequest request, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var result = await messages.CreateAsync(user, departureId, request, cancellationToken);
        switch (result.Outcome)
        {
            case PassengerMessageOutcome.Done:
                auditLog.MessagePublished(user, departureId, result.Message!.Id);
                return Created($"/api/public/departures/{departureId}", result.Message);
            case PassengerMessageOutcome.Conflict:
                return NotCurrentDeparture();
            default:
                auditLog.MessageNotFound(user, MessageAction.Publish, departureId, null);
                return NotFound();
        }
    }

    [HttpPut("{departureId:int}/messages/{messageId:guid}")]
    public async Task<ActionResult<PassengerMessageDto>> Update(
        int departureId, Guid messageId, UpdatePassengerMessageRequest request, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var result = await messages.UpdateAsync(user, departureId, messageId, request, cancellationToken);
        switch (result.Outcome)
        {
            case PassengerMessageOutcome.Done:
                auditLog.MessageChanged(user, departureId, messageId);
                return Ok(result.Message);
            case PassengerMessageOutcome.Conflict:
                return NotCurrentDeparture();
            default:
                auditLog.MessageNotFound(user, MessageAction.Change, departureId, messageId);
                return NotFound();
        }
    }

    [HttpPost("{departureId:int}/messages/{messageId:guid}/hide")]
    public async Task<IActionResult> Hide(int departureId, Guid messageId, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var result = await messages.HideAsync(user, departureId, messageId, cancellationToken);
        switch (result.Outcome)
        {
            case PassengerMessageOutcome.Done:
                auditLog.MessageHidden(user, departureId, messageId);
                return NoContent();
            case PassengerMessageOutcome.Conflict:
                return NotCurrentDeparture();
            default:
                auditLog.MessageNotFound(user, MessageAction.Hide, departureId, messageId);
                return NotFound();
        }
    }

    private ObjectResult NotCurrentDeparture() =>
        Problem(title: "Avgången är inte fartygets pågående avgång.", statusCode: StatusCodes.Status409Conflict);
}
