using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class PublicDeparturesSetup
{
    public static IServiceCollection AddPublicDepartures(this IServiceCollection services)
    {
        services.AddScoped<IPublicDepartureRepository, PublicDepartureRepository>();
        services.AddScoped<IPublicDepartureService, PublicDepartureService>();
        return services;
    }
}
