using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/handover-notes")]
public class HandoverNotesController(IHandoverNoteService handoverNotes) : ControllerBase
{
    // The policy gives 403 to staff and the route manager before the body is read (AK-2.2.4, MB-2.1).
    [HttpPost]
    [Authorize(Policy = Policies.ShiftLeader)]
    public async Task<ActionResult<HandoverNoteDto>> Create(
        CreateHandoverNoteRequest request, CancellationToken cancellationToken)
    {
        var note = await handoverNotes.CreateAsync(CurrentUser.From(User), request, cancellationToken);

        // Only the latest note can be read, so Location points at it until a newer one is written.
        return CreatedAtAction(nameof(GetLatest), null, note);
    }

    // Every role may read, so the fallback policy is enough. UnitChoice decides the unit (MB-1.3), and a unit that
    // does not exist gives 404.
    [HttpGet("latest")]
    public async Task<ActionResult<HandoverNoteDto>> GetLatest(
        [FromQuery] UnitQuery query, CancellationToken cancellationToken)
    {
        var choice = UnitChoice.For(CurrentUser.From(User), query);
        if (!choice.IsValid)
        {
            ModelState.AddModelError("unit", UnitChoice.Error);
            return ValidationProblem(ModelState);
        }

        if (choice.Unit is not { } unit)
        {
            return NotFound();
        }

        var latest = await handoverNotes.GetLatestAsync(unit, cancellationToken);
        if (!latest.UnitExists)
        {
            return NotFound();
        }

        return latest.Note is null ? NoContent() : Ok(latest.Note);
    }
}
