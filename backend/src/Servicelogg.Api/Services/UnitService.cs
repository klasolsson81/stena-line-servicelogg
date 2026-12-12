using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class UnitService(IUnitRepository units) : IUnitService
{
    public async Task<IReadOnlyList<UnitDto>> ListShipsAsync(CancellationToken cancellationToken) =>
        (await units.ListShipsAsync(cancellationToken)).Select(_ => new UnitDto(0, "")).ToList();

    public async Task<IReadOnlyList<UnitDto>> ListTerminalsAsync(CancellationToken cancellationToken) =>
        (await units.ListTerminalsAsync(cancellationToken)).Select(_ => new UnitDto(0, "")).ToList();
}
