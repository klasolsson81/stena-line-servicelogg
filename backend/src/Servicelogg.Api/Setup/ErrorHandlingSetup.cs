namespace Servicelogg.Api.Setup;

public static class ErrorHandlingSetup
{
    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();

        // Kestrel rejects a too large body with BadHttpRequestException (413). Keep that status instead of 500.
        services.Configure<ExceptionHandlerOptions>(options => options.StatusCodeSelector = exception =>
            exception is BadHttpRequestException badRequest
                ? badRequest.StatusCode
                : StatusCodes.Status500InternalServerError);

        return services;
    }

    public static WebApplication UseErrorHandling(this WebApplication app)
    {
        // In Development, WebApplication adds the developer exception page itself.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler();
        }

        app.UseStatusCodePages();
        return app;
    }
}
