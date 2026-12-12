using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class MetricsService(IMetricsRepository metrics, IDepartureRepository departures, TimeProvider timeProvider)
    : IMetricsService
{
    public static readonly TimeSpan Period = TimeSpan.FromDays(1);

    public Task<MetricsDto> GetAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        return Task.FromResult(new MetricsDto(now - Period, now, new RatioDto(0, 0), new RatioDto(0, 0)));
    }
}
