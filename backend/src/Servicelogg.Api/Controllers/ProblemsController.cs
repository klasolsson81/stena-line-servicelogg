using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/problems")]
public class ProblemsController(IProblemService problemService, AuditLog auditLog) : ControllerBase
{
    // The policy gives 403 to the route manager before the body is read (AK-1.1.6).
    [HttpPost]
    [Authorize(Policy = Policies.UnitStaff)]
    public async Task<ActionResult<ProblemDto>> Create(
        CreateProblemRequest request, CancellationToken cancellationToken)
    {
        var problem = await problemService.CreateAsync(CurrentUser.From(User), request, cancellationToken);
        return problem is null
            ? NoCurrentDeparture()
            : CreatedAtAction(nameof(Get), new { id = problem.Id }, problem);
    }

    // Every role may read a problem, so the fallback policy is enough. What the user may see is decided in the query,
    // and a problem outside it gives the same 404 as one that does not exist (MB-1.1).
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProblemDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var problem = await problemService.GetAsync(user, id, cancellationToken);
        if (problem is null)
        {
            auditLog.ProblemNotFound(user, ProblemAction.Read, id);
            return NotFound();
        }

        return Ok(problem);
    }

    // Every role sees an overview, so the fallback policy is enough. UnitChoice decides the unit (MB-1.3), and a
    // unit that does not exist gives 404.
    [HttpGet]
    public async Task<ActionResult<UnitProblemsDto>> GetOpen(
        [FromQuery] UnitQuery query, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var choice = UnitChoice.For(user, query);
        if (!choice.IsValid)
        {
            ModelState.AddModelError("unit", UnitChoice.Error);
            return ValidationProblem(ModelState);
        }

        var overview = choice.Unit is { } unit
            ? await problemService.GetOpenAsync(user, unit, cancellationToken)
            : null;
        return overview is null ? NotFound() : Ok(overview);
    }

    // Staff correct their own open problem during the shift, shift leaders every open problem on their unit (US-1.3).
    // The policy gives 403 to the route manager, and the service decides the rest.
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.UnitStaff)]
    public async Task<ActionResult<ProblemDto>> Update(
        Guid id, UpdateProblemRequest request, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var result = await problemService.UpdateAsync(user, id, request, cancellationToken);
        switch (result.Outcome)
        {
            case ProblemOutcome.Done:
                auditLog.ProblemCorrected(user, id);
                return Ok(result.Problem);
            case ProblemOutcome.Forbidden:
                return Problem(
                    title: "Bara skiftledaren får ändra problemet nu.", statusCode: StatusCodes.Status403Forbidden);
            default:
                auditLog.ProblemNotFound(user, ProblemAction.Correct, id);
                return NotFound();
        }
    }

    // The policy gives 403 to staff and the route manager before the body is read (AK-2.1.4, MB-2.1). There is no
    // DELETE, so a problem is never deleted and DELETE gives 405 (KF-6).
    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = Policies.ShiftLeader)]
    public async Task<ActionResult<ProblemDto>> Close(
        Guid id, CloseProblemRequest request, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var result = await problemService.CloseAsync(user, id, request, cancellationToken);
        switch (result.Outcome)
        {
            case ProblemOutcome.Done:
                return Ok(result.Problem);
            case ProblemOutcome.Conflict:
                return NoCurrentDeparture();
            default:
                auditLog.ProblemNotFound(user, ProblemAction.Close, id);
                return NotFound();
        }
    }

    // The policy gives 403 to staff and the route manager before the body is read (MB-2.1). A problem on another unit or
    // a closed one gives 404 (MB-1.2).
    [HttpPut("{id:guid}/assignee")]
    [Authorize(Policy = Policies.ShiftLeader)]
    public async Task<ActionResult<ProblemDto>> Assign(
        Guid id, AssignProblemRequest request, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        var result = await problemService.AssignAsync(user, id, request, cancellationToken);
        if (result.Outcome == ProblemOutcome.Done)
        {
            auditLog.ProblemAssigned(user, id);
            return Ok(result.Problem);
        }

        auditLog.ProblemNotFound(user, ProblemAction.Assign, id);
        return NotFound();
    }

    // The policy gives 403 to the route manager, who logs no problems and so has no form to warn in (UC-1.A3).
    [HttpGet("similar")]
    [Authorize(Policy = Policies.UnitStaff)]
    public async Task<ActionResult<List<ProblemDto>>> GetSimilar(
        [FromQuery] SimilarProblemsQuery query, CancellationToken cancellationToken) =>
        Ok(await problemService.GetSimilarAsync(CurrentUser.From(User), query, cancellationToken));

    private ObjectResult NoCurrentDeparture() =>
        Problem(title: "Fartyget har ingen pågående avgång.", statusCode: StatusCodes.Status409Conflict);
}
