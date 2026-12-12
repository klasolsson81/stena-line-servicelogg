using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;

namespace Servicelogg.UnitTests.Services;

public class UnitChoiceTests
{
    private static readonly Unit Nordvind = new(UnitType.Ship, 1);

    [Theory]
    [Trait("Abuse", "MB-1.3")]
    [InlineData(null, null)]
    [InlineData(2, null)]
    [InlineData(null, 1)]
    [InlineData(2, 1)]
    public void Staff_and_shift_leaders_get_their_own_unit_whatever_the_query(int? shipId, int? terminalId)
    {
        foreach (var role in new[] { Roles.Staff, Roles.ShiftLeader })
        {
            var choice = UnitChoice.For(new CurrentUser("malin", role, Nordvind), new UnitQuery(shipId, terminalId));

            Assert.Equal(new UnitChoice(Nordvind, IsValid: true), choice);
        }
    }

    [Fact]
    [Trait("Krav", "AK-1.2.2")]
    public void The_route_manager_gets_the_ship_or_terminal_in_the_query()
    {
        var eva = new CurrentUser("eva", Roles.RouteManager, Unit: null);

        Assert.Equal(
            new UnitChoice(new Unit(UnitType.Ship, 2), IsValid: true),
            UnitChoice.For(eva, new UnitQuery(ShipId: 2, TerminalId: null)));
        Assert.Equal(
            new UnitChoice(new Unit(UnitType.Terminal, 1), IsValid: true),
            UnitChoice.For(eva, new UnitQuery(ShipId: null, TerminalId: 1)));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(2, 1)]
    public void The_route_manager_must_choose_exactly_one_unit(int? shipId, int? terminalId)
    {
        var eva = new CurrentUser("eva", Roles.RouteManager, Unit: null);

        Assert.False(UnitChoice.For(eva, new UnitQuery(shipId, terminalId)).IsValid);
    }

    // Every staff token has a unit. If one does not, the user sees nothing rather than the unit in the query.
    [Fact]
    public void Staff_without_a_unit_get_no_unit_also_with_a_unit_in_the_query()
    {
        var choice = UnitChoice.For(
            new CurrentUser("malin", Roles.Staff, Unit: null), new UnitQuery(ShipId: 1, TerminalId: null));

        Assert.Equal(new UnitChoice(Unit: null, IsValid: true), choice);
    }
}
