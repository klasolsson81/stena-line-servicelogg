using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// The route manager's choice of unit in the query: shipId or terminalId (docs/06). Staff and shift leaders always see
// the unit in their token, so their query is never read (MB-1.3).
public record UnitQuery(int? ShipId, int? TerminalId)
{
    // The unit when the query names exactly one, otherwise null.
    public Unit? Chosen() => (ShipId, TerminalId) switch
    {
        ({ } shipId, null) => new Unit(UnitType.Ship, shipId),
        (null, { } terminalId) => new Unit(UnitType.Terminal, terminalId),
        _ => null,
    };
}
