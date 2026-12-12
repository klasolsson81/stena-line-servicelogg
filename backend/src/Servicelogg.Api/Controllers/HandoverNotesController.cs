using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Servicelogg.Api.Domain;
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

    // Every role may read, so the fallback policy is enough. The unit is the one in the token. Only the route manager,
    // who has no unit, names one in the query. For everyone else the query is ignored (MB-1.3).
    [HttpGet("latest")]
    public async Task<ActionResult<HandoverNoteDto>> GetLatest(
        [FromQuery] int? shipId, [FromQuery] int? terminalId, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var unit = user.Role == Roles.RouteManager ? UnitFromQuery(shipId, terminalId) : user.Unit;
        if (unit is null)
        {
            return user.Role == Roles.RouteManager ? ValidationProblem(OneUnitRequired()) : NotFound();
        }

        var latest = await handoverNotes.GetLatestAsync(unit, cancellationToken);
        if (!latest.UnitExists)
        {
            return NotFound();
        }

        return latest.Note is null ? NoContent() : Ok(latest.Note);
    }

    // Exactly one of the two ids, as in GET /api/problems.
    private static Unit? UnitFromQuery(int? shipId, int? terminalId) => (shipId, terminalId) switch
    {
        ({ } ship, null) => new Unit(UnitType.Ship, ship),
        (null, { } terminal) => new Unit(UnitType.Terminal, terminal),
        _ => null,
    };

    private ModelStateDictionary OneUnitRequired()
    {
        ModelState.AddModelError("unit", "Give exactly one of shipId and terminalId.");
        return ModelState;
    }
}
