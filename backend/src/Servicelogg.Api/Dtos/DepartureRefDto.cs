using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

public record DepartureRefDto(int Id, string Code, string From, string To, DateTimeOffset DepartsAt)
{
    // The departure must come with its terminals.
    public static DepartureRefDto Of(Departure departure) => new(
        departure.Id, departure.Code, departure.FromTerminal.Name, departure.ToTerminal.Name, departure.DepartsAt);
}
