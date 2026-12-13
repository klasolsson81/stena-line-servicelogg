using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Servicelogg.Api.Setup;

// The limits on the endpoints that answer without a token, counted for each client: auth on login, refresh and logout
// (#45) and public on the page for passengers (#57). Program.cs puts UseForwardedHeaders and UseRateLimiter in the
// pipeline.
public static class RateLimitSetup
{
    public const string AuthPolicy = "auth";
    public const string PublicPolicy = "public";

    private const string ForwardLimitSetting = "ForwardedHeaders:ForwardLimit";
    private const string HeaderNameSetting = "ForwardedHeaders:ForwardedForHeaderName";
    private const string HostForwardedHeadersSetting = "ForwardedHeaders_Enabled";

    public static IServiceCollection AddRateLimits(this IServiceCollection services)
    {
        AddClientAddress(services);
        AddRejection(services);
        AddFixedWindowPolicy(services, AuthPolicy, "RateLimit:Auth");
        AddFixedWindowPolicy(services, PublicPolicy, "RateLimit:Public");
        return services;
    }

    // The proxies in front of the API add the address they got the call from last in X-Forwarded-For, but keep what the
    // client wrote there. Only the last ForwardLimit addresses come from the platform, so only they are read. The lists
    // of known proxies are empty, because the platform's addresses are not known in advance. In production the address
    // is read from Cloudflare's CF-Connecting-IP instead (#152): Cloudflare always writes it with one address of its own,
    // while Render does not document how many proxies add to X-Forwarded-For.
    private static void AddClientAddress(IServiceCollection services)
    {
        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IConfiguration>((forwarded, configuration) =>
            {
                forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
                forwarded.ForwardLimit = configuration.GetValue<int>(ForwardLimitSetting);
                forwarded.ForwardedForHeaderName =
                    configuration[HeaderNameSetting] ?? ForwardedHeadersDefaults.XForwardedForHeaderName;
                forwarded.KnownProxies.Clear();
                forwarded.KnownIPNetworks.Clear();
            })
            .Validate(
                forwarded => forwarded.ForwardLimit >= 1,
                $"{ForwardLimitSetting} must be at least 1: the number of proxies in front of the API, 2 at Render.")
            .Validate(
                forwarded => !string.IsNullOrWhiteSpace(forwarded.ForwardedForHeaderName),
                $"{HeaderNameSetting} must name a header, for example X-Forwarded-For, or CF-Connecting-IP at Render.")
            .Validate<IConfiguration>(
                (_, configuration) => !IsTrue(configuration[HostForwardedHeadersSetting]),
                $"{HostForwardedHeadersSetting} (ASPNETCORE_FORWARDEDHEADERS_ENABLED) must not be true. The host would "
                + "then read X-Forwarded-For before Program.cs does, and the limit would count the address that the "
                + "client wrote itself.")
            .ValidateOnStart();
    }

    private static void AddRejection(IServiceCollection services) =>
        services.AddRateLimiter(rateLimiter =>
        {
            rateLimiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            rateLimiter.OnRejected = async (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                // ASP.NET Core has no title for 429, so UseStatusCodePages would write only the status.
                await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(
                    new ProblemDetailsContext
                    {
                        HttpContext = context.HttpContext,
                        ProblemDetails =
                        {
                            Type = "https://tools.ietf.org/html/rfc6585#section-4",
                            Title = "För många försök. Vänta en stund och försök igen.",
                        },
                    });
            };
        });

    // The rate limiter keeps the partitions of each policy apart, so a client over one limit is not stopped by the other.
    private static void AddFixedWindowPolicy(IServiceCollection services, string policy, string section)
    {
        // Like RefreshToken:Lifetime: a limit or a window of zero would stop every call, so the API stops at start.
        services.AddOptions<RateLimitOptions>(policy)
            .BindConfiguration(section)
            .Validate(limit => limit.PermitLimit > 0, $"{section}:PermitLimit must be more than zero, for example 5.")
            .Validate(
                limit => limit.Window > TimeSpan.Zero,
                $"{section}:Window must be more than zero, for example 00:01:00 for a minute.")
            .ValidateOnStart();

        // The limit and the window are read from the validated options when the first call needs the policy.
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptionsMonitor<RateLimitOptions>>((rateLimiter, limits) =>
                rateLimiter.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                    _ =>
                    {
                        var limit = limits.Get(policy);
                        return new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = limit.PermitLimit,
                            Window = limit.Window,
                        };
                    })));
    }

    // Compared as the host compares it, so that every value that turns on the host's UseForwardedHeaders stops the API.
    private static bool IsTrue(string? setting) => string.Equals(setting, "true", StringComparison.OrdinalIgnoreCase);
}
