using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class UnitQueryTests
{
    [Fact]
    [Trait("Krav", "AK-1.2.2")]
    public void A_ship_or_a_terminal_alone_is_the_chosen_unit()
    {
        Assert.Equal(new Unit(UnitType.Ship, 1), new UnitQuery(ShipId: 1, TerminalId: null).Chosen());
        Assert.Equal(new Unit(UnitType.Terminal, 2), new UnitQuery(ShipId: null, TerminalId: 2).Chosen());
    }

    // The route manager must name exactly one unit (docs/06).
    [Theory]
    [InlineData(null, null)]
    [InlineData(1, 2)]
    public void No_unit_or_both_kinds_choose_nothing(int? shipId, int? terminalId)
    {
        Assert.Null(new UnitQuery(shipId, terminalId).Chosen());
    }
}
