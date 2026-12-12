using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/metrics")]
public class MetricsController(IMetricsService metricsService) : ControllerBase
{
    [HttpGet]
    public Task<MetricsDto> Get(CancellationToken cancellationToken) => metricsService.GetAsync(cancellationToken);
}
