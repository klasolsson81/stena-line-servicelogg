using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IUnitService
{
    Task<IReadOnlyList<UnitDto>> ListShipsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<UnitDto>> ListTerminalsAsync(CancellationToken cancellationToken);
}
