using Microsoft.AspNetCore.Identity;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class AuthSetup
{
    public static IServiceCollection AddAuth(this IServiceCollection services)
    {
        // Identity without its pages and cookies: the API only answers with JSON and tokens.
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

        return services;
    }
}
