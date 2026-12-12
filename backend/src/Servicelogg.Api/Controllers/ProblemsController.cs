using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
}
