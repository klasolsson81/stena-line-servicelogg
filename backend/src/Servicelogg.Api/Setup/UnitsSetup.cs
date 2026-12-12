using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class UnitsSetup
{
    public static IServiceCollection AddUnits(this IServiceCollection services)
    {
        services.AddScoped<IUnitRepository, UnitRepository>();
        services.AddScoped<IUnitService, UnitService>();
        return services;
    }
}
