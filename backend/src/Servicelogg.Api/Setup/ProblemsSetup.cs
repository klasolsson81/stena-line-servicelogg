using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class ProblemsSetup
{
    public static IServiceCollection AddProblems(this IServiceCollection services)
    {
        services.AddScoped<IProblemRepository, ProblemRepository>();
        services.AddScoped<IDepartureRepository, DepartureRepository>();
        services.AddScoped<IProblemService, ProblemService>();
        services.AddSingleton<AuditLog>();
        return services;
    }
}
