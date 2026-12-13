namespace Servicelogg.Api.Setup;

// The headers that tell the browser how to treat the API's answers, whatever the status (MB-7.1). The API answers only
// JSON, so no browser may guess another type, show an answer in a frame or send the API's address on as a referrer.
public static class SecurityHeadersSetup
{
    // A year, the same as the frontend's header in render.yaml.
    private const string Hsts = "max-age=31536000";

    public static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        // Development runs on http://localhost. Elsewhere HSTS is sent on every answer: Render ends TLS in front of the
        // API, so the API sees HTTP also when the client used HTTPS, and a browser ignores the header over HTTP.
        var sendHsts = !app.Environment.IsDevelopment();

        app.Use((context, next) =>
        {
            // When the answer starts, because UseExceptionHandler clears the headers of an answer that failed.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                if (sendHsts)
                {
                    headers.StrictTransportSecurity = Hsts;
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
        return app;
    }
}
