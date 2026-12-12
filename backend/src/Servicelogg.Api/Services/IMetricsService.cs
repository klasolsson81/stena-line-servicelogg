using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IMetricsService
{
    // M-1 over the last 30 days: the share of the problems logged that were fixed within the shift, and the share of
    // the High problems logged that stayed open for more than one shift.
    Task<MetricsDto> GetAsync(CancellationToken cancellationToken);
}
