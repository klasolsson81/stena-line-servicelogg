namespace Servicelogg.Api.Dtos;

public record DepartureRefDto(int Id, string Code, string From, string To, DateTimeOffset DepartsAt);
