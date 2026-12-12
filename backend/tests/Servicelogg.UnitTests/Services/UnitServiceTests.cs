using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

public class UnitServiceTests
{
    private readonly FakeUnitRepository units = new();

    [Fact]
    [Trait("Krav", "AK-1.2.2")]
    public async Task The_ships_and_the_terminals_are_listed_with_id_and_name_in_the_repositorys_order()
    {
        var service = new UnitService(units);

        var ships = await service.ListShipsAsync(TestContext.Current.CancellationToken);
        var terminals = await service.ListTerminalsAsync(TestContext.Current.CancellationToken);

        Assert.Equal([new UnitDto(1, "Fartyg 1"), new UnitDto(2, "Fartyg 2")], ships);
        Assert.Equal([new UnitDto(1, "Terminal 1"), new UnitDto(2, "Terminal 2")], terminals);
    }
}
