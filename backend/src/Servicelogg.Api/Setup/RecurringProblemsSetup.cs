using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class RecurringProblemsSetup
{
    public static IServiceCollection AddRecurringProblems(this IServiceCollection services)
    {
        services.AddScoped<IRecurringProblemRepository, RecurringProblemRepository>();
        services.AddScoped<IRecurringProblemService, RecurringProblemService>();
        return services;
    }
}
