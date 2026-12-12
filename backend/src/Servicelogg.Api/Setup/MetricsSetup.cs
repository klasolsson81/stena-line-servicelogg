using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class MetricsSetup
{
    public static IServiceCollection AddMeasures(this IServiceCollection services)
    {
        services.AddScoped<IMetricsRepository, MetricsRepository>();
        services.AddScoped<IMetricsService, MetricsService>();
        return services;
    }
}
