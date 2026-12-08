namespace Servicelogg.Api.Setup;

public static class FrontendCorsSetup
{
    public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origin = configuration["Frontend:Origin"];
        if (string.IsNullOrWhiteSpace(origin))
        {
            throw new InvalidOperationException("Frontend:Origin is not configured.");
        }

        return services.AddCors(options => options.AddDefaultPolicy(policy =>
            policy.WithOrigins(origin).AllowAnyHeader().AllowAnyMethod()));
    }
}
