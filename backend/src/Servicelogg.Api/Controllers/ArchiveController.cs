using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/archive")]
public class ArchiveController(IArchiveService archive) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProblemDto>>> Search(
        [FromQuery] ArchiveQuery query, CancellationToken cancellationToken) =>
        Ok(await archive.SearchAsync(query, cancellationToken));
}
