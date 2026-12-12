using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class ArchiveSetup
{
    public static IServiceCollection AddArchive(this IServiceCollection services)
    {
        services.AddScoped<IArchiveRepository, ArchiveRepository>();
        services.AddScoped<IArchiveService, ArchiveService>();
        return services;
    }
}
