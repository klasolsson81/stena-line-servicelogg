using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

// The measures M-1 and M-2 follow up the whole route, so they belong to the route manager (docs/06).
[ApiController]
[Route("api/metrics")]
[Authorize(Policy = Policies.RouteManager)]
public class MetricsController(IMetricsService metricsService) : ControllerBase
{
    [HttpGet]
    public Task<MetricsDto> Get(CancellationToken cancellationToken) => metricsService.GetAsync(cancellationToken);
}
