using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

// The units the route manager chooses between in V-2, V-7 and V-8. Staff and shift leaders see only their own unit,
// so they get 403 (#33).
[ApiController]
[Route("api")]
[Authorize(Policy = Policies.RouteManager)]
public class UnitsController(IUnitService unitService) : ControllerBase
{
    [HttpGet("ships")]
    public Task<IReadOnlyList<UnitDto>> Ships(CancellationToken cancellationToken) =>
        unitService.ListShipsAsync(cancellationToken);

    [HttpGet("terminals")]
    public Task<IReadOnlyList<UnitDto>> Terminals(CancellationToken cancellationToken) =>
        unitService.ListTerminalsAsync(cancellationToken);
}
