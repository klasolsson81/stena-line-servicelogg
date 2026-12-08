using Microsoft.AspNetCore.Authorization;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

// The authorization matrix in docs/06 as policies, all in one place. Controllers name a policy, never a role.
public static class AuthorizationSetup
{
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            // Everything needs a valid token unless the endpoint is marked as open with AllowAnonymous, so a new
            // endpoint is closed until someone opens it on purpose (#42).
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.UnitStaff, policy => policy
                .RequireRole(Roles.Staff, Roles.ShiftLeader)
                .RequireUnit(TokenClaims.Ship, TokenClaims.Terminal))
            .AddPolicy(Policies.ShiftLeader, policy => policy
                .RequireRole(Roles.ShiftLeader)
                .RequireUnit(TokenClaims.Ship, TokenClaims.Terminal))
            .AddPolicy(Policies.ShipShiftLeader, policy => policy
                .RequireRole(Roles.ShiftLeader)
                .RequireUnit(TokenClaims.Ship))
            .AddPolicy(Policies.RouteManager, policy => policy.RequireRole(Roles.RouteManager));
        return services;
    }

    // Staff and shift leaders work with the data on their own unit, which the token names with unit_type and unit_id.
    private static AuthorizationPolicyBuilder RequireUnit(
        this AuthorizationPolicyBuilder policy, params string[] unitTypes) =>
        policy.RequireClaim(TokenClaims.UnitType, unitTypes).RequireClaim(TokenClaims.UnitId);
}
