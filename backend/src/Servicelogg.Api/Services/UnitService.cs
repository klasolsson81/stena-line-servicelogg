using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class UnitService(IUnitRepository units) : IUnitService
{
    public async Task<IReadOnlyList<UnitDto>> ListShipsAsync(CancellationToken cancellationToken) =>
        (await units.ListShipsAsync(cancellationToken)).Select(s => new UnitDto(s.Id, s.Name)).ToList();

    public async Task<IReadOnlyList<UnitDto>> ListTerminalsAsync(CancellationToken cancellationToken) =>
        (await units.ListTerminalsAsync(cancellationToken)).Select(t => new UnitDto(t.Id, t.Name)).ToList();
}
