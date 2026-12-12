using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// The route manager's choice of unit in the query: shipId or terminalId (docs/06). UnitChoice reads it only for the
// route manager (MB-1.3).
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
