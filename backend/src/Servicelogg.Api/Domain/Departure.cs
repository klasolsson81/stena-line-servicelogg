namespace Servicelogg.Api.Domain;

public class Departure
{
    public int Id { get; set; }
    public required string Code { get; set; }

    public int RouteId { get; set; }
    public FerryRoute Route { get; set; } = null!;

    public int ShipId { get; set; }
    public Ship Ship { get; set; } = null!;

    public int FromTerminalId { get; set; }
    public Terminal FromTerminal { get; set; } = null!;

    public int ToTerminalId { get; set; }
    public Terminal ToTerminal { get; set; } = null!;

    public DateTimeOffset DepartsAt { get; set; }
    public DateTimeOffset ArrivesAt { get; set; }
}
