using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

// The only part of the API that is open without a token, apart from login, refresh, logout and /health (AK-3.4.4).
// AllowAnonymous is on each action and not on the class, so an action added here later is behind the fallback policy
// until someone opens it on purpose. The limit public stops one client from wearing the API down (#57, MB-3.2).
[ApiController]
[EnableRateLimiting(RateLimitSetup.PublicPolicy)]
[Route("api/public/departures")]
public class PublicDeparturesController(IPublicDepartureService departures) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<PublicDepartureDto>>> GetToday(
        CancellationToken cancellationToken) =>
        Ok(await departures.GetTodayAsync(cancellationToken));

    // No {departureId:int}: a path that no route matches falls under the fallback policy and would give a visitor 401.
    // Here an id that is not a whole number fails the model binding instead, and [ApiController] answers 400 (docs/06).
    [HttpGet("{departureId}")]
    [AllowAnonymous]
    public async Task<ActionResult<PublicDepartureDetailDto>> Get(int departureId, CancellationToken cancellationToken)
    {
        var departure = await departures.GetAsync(departureId, cancellationToken);
        return departure is null ? NotFound() : Ok(departure);
    }
}
