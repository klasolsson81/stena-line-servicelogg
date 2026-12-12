using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/problems")]
public class ProblemsController(IProblemService problemService) : ControllerBase
{
    // The policy gives 403 to the route manager before the body is read (AK-1.1.6).
    [HttpPost]
    [Authorize(Policy = Policies.UnitStaff)]
    public async Task<ActionResult<ProblemDto>> Create(
        CreateProblemRequest request, CancellationToken cancellationToken)
    {
        var problem = await problemService.CreateAsync(CurrentUser.From(User), request, cancellationToken);
        return problem is null
            ? Problem(title: "Fartyget har ingen pågående avgång.", statusCode: StatusCodes.Status409Conflict)
            : CreatedAtAction(nameof(Get), new { id = problem.Id }, problem);
    }

    // Every role may read a problem, so the fallback policy is enough. What the user may see is decided in the query,
    // and a problem outside it gives the same 404 as one that does not exist (MB-1.1).
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProblemDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var problem = await problemService.GetAsync(CurrentUser.From(User), id, cancellationToken);
        return problem is null ? NotFound() : Ok(problem);
    }

    // Every role sees an overview, so the fallback policy is enough. The route manager chooses the unit with exactly
    // one of shipId and terminalId. Staff and shift leaders always get their own unit, and their query is not read
    // (MB-1.3). A unit that does not exist gives 404.
    [HttpGet]
    public async Task<ActionResult<UnitProblemsDto>> GetOpen(
        [FromQuery] UnitQuery query, CancellationToken cancellationToken)
    {
        var user = CurrentUser.From(User);
        if (user.Role == Roles.RouteManager && query.Chosen() is null)
        {
            ModelState.AddModelError("unit", "Ange precis ett av shipId och terminalId.");
            return ValidationProblem(ModelState);
        }

        var overview = await problemService.GetOpenAsync(user, query, cancellationToken);
        return overview is null ? NotFound() : Ok(overview);
    }
}
