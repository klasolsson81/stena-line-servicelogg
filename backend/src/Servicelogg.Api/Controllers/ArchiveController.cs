using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/archive")]
[Authorize(Policy = Policies.RouteManager)]
public class ArchiveController(IArchiveService archive) : ControllerBase
{
    // The archive only reads, and only the route manager reads it: the policy gives 403 to everyone else before the
    // query is read, and there is no other method on the route to edit, delete or reopen (AK-3.2.2).
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProblemDto>>> Search(
        [FromQuery] ArchiveQuery query, CancellationToken cancellationToken) =>
        Ok(await archive.SearchAsync(query, cancellationToken));
}
