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
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireUser().Build())
            .AddPolicy(Policies.UnitStaff, policy => policy
                .RequireUser()
                .RequireRole(Roles.Staff, Roles.ShiftLeader)
                .RequireUnit(UnitType.Ship, UnitType.Terminal))
            .AddPolicy(Policies.ShiftLeader, policy => policy
                .RequireUser()
                .RequireRole(Roles.ShiftLeader)
                .RequireUnit(UnitType.Ship, UnitType.Terminal))
            .AddPolicy(Policies.ShipShiftLeader, policy => policy
                .RequireUser()
                .RequireRole(Roles.ShiftLeader)
                .RequireUnit(UnitType.Ship))
            .AddPolicy(Policies.RouteManager, policy => policy.RequireUser().RequireRole(Roles.RouteManager));
        return services;
    }

    // A valid token with a user that CurrentUser can read. Without it the request gets 403 here, not a 500 later.
    private static AuthorizationPolicyBuilder RequireUser(this AuthorizationPolicyBuilder policy) =>
        policy.RequireAuthenticatedUser().RequireAssertion(context => CurrentUser.Read(context.User) is not null);

    // Staff and shift leaders work with the data on their own unit, which the token names with unit_type and unit_id.
    // The unit is read as the services read it, so the policy and the services always agree on it.
    private static AuthorizationPolicyBuilder RequireUnit(
        this AuthorizationPolicyBuilder policy, params UnitType[] unitTypes) =>
        policy.RequireAssertion(context =>
            CurrentUser.Read(context.User)?.Unit is { } unit && unitTypes.Contains(unit.Type));
}
