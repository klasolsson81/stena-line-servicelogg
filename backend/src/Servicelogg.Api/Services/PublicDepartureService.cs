using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class PublicDepartureService(IPublicDepartureRepository departures, TimeProvider timeProvider)
    : IPublicDepartureService
{
    public async Task<IReadOnlyList<PublicDepartureDto>> GetTodayAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var startOfDay = CustomerDay.ToUtc(CustomerDay.DateOf(now), TimeOnly.MinValue);
        var today = await departures.ListDepartingAsync(startOfDay, CustomerDay.EndOf(now), cancellationToken);
        return [.. today.Select(PublicDepartureDto.Of)];
    }

    public async Task<PublicDepartureDetailDto?> GetAsync(int departureId, CancellationToken cancellationToken)
    {
        var departure = await departures.FindAsync(departureId, cancellationToken);
        return departure is null
            ? null
            : PublicDepartureDetailDto.Of(
                departure, await departures.ListVisibleMessagesAsync(departureId, cancellationToken));
    }
}
