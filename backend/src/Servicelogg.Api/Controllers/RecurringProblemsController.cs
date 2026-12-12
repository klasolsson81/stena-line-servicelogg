using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/recurring-problems")]
[Authorize(Policy = Policies.RouteManager)]
public class RecurringProblemsController(IRecurringProblemService recurringProblems) : ControllerBase
{
    // The policy gives 403 to everyone but the route manager before the query is read. The route manager sees the
    // whole route, so the ship is only a filter and not a boundary (docs/06, Inget i anropet styr avgränsningen).
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecurringProblemDto>>> Get(
        [FromQuery] RecurringProblemsQuery query, CancellationToken cancellationToken)
    {
        var topFive = await recurringProblems.GetTopFiveAsync(query.ShipId!.Value, cancellationToken);
        return topFive is null ? NotFound() : Ok(topFive);
    }
}
