using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class AuthSetup
{
    public static IServiceCollection AddAuth(this IServiceCollection services)
    {
        AddIdentity(services);
        AddJwt(services);
        AddRefreshTokens(services);
        services.AddAuthorization();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<ILoginLock, LoginLock>();
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }

    // Identity without its pages and cookies: the API only answers with JSON and tokens.
    private static void AddIdentity(IServiceCollection services)
    {
        services.AddIdentityCore<AppUser>(options =>
            {
                options.Password.RequiredLength = 12;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddUserManager<AppUserManager>();

        // Identity registers the hasher as scoped, but it keeps no state. As a singleton, the PasswordVerifier
        // singleton can use it and make the hash for unknown e-mails once, not on every login.
        services.Replace(ServiceDescriptor.Singleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>());
        services.AddSingleton<PasswordVerifier>();
    }

    private static void AddJwt(IServiceCollection services)
    {
        // ValidateOnStart stops the API when the key is missing or too short. Program.cs runs the check before the
        // migration.
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                jwt => Encoding.UTF8.GetByteCount(jwt.Key) >= JwtOptions.MinimumKeyBytes,
                $"Jwt:Key must be at least {JwtOptions.MinimumKeyBytes} bytes. Set it with dotnet user-secrets " +
                "locally and with the environment variable Jwt__Key in production, never in appsettings.json.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // The parameters are set from the validated JwtOptions when the first request needs them.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, TimeProvider>((bearer, jwtOptions, timeProvider) =>
            {
                var jwt = jwtOptions.Value;

                // Keeps the claim names from the token, so that sub stays sub and role stays role.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CreateSigningKey(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    LifetimeValidator = LifetimeOn(timeProvider),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = TokenClaims.Role,
                };
            });
    }

    private static void AddRefreshTokens(IServiceCollection services)
    {
        // Like the key: a lifetime of zero would stop every refresh, so the API stops before it migrates the database.
        services.AddOptions<RefreshTokenOptions>()
            .BindConfiguration(RefreshTokenOptions.SectionName)
            .Validate(
                refreshTokens => refreshTokens.Lifetime > TimeSpan.Zero,
                "RefreshToken:Lifetime must be more than zero, for example 7.00:00:00 for 7 days.")
            .ValidateOnStart();

        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
    }

    // The built-in check reads the system clock. This one has the same rules but reads TimeProvider, the clock that
    // issued the token, so that the tests can let a token expire: exp may have passed by at most ClockSkew, nbf may be
    // at most ClockSkew ahead, and nbf may not be after exp.
    private static LifetimeValidator LifetimeOn(TimeProvider timeProvider) =>
        (notBefore, expires, _, parameters) =>
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            return expires >= now - parameters.ClockSkew
                && (notBefore is null || (notBefore <= expires && notBefore <= now + parameters.ClockSkew));
        };
}
