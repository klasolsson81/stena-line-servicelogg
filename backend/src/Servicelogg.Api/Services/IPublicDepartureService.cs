using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

// The public page (US-3.4). Nothing here knows who calls, since a visitor has no token.
public interface IPublicDepartureService
{
    // The departures of the day in Europe/Stockholm.
    Task<IReadOnlyList<PublicDepartureDto>> GetTodayAsync(CancellationToken cancellationToken);

    // Any seeded departure, so that the link from POST .../messages works also when the departure leaves tomorrow.
    // Null when there is no such departure.
    Task<PublicDepartureDetailDto?> GetAsync(int departureId, CancellationToken cancellationToken);
}
