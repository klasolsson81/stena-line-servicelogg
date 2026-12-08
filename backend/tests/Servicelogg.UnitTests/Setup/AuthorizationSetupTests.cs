using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Setup;

namespace Servicelogg.UnitTests.Setup;

// The role policies against the columns of the authorization matrix in docs/06: who may do what, before any data is
// read. Each row is a user in a column, and the policies that do not let that user in give 403.
public class AuthorizationSetupTests
{
    private const string Ship = "Ship";
    private const string Terminal = "Terminal";

    [Theory]
    [InlineData(Roles.Staff, Ship, Policies.UnitStaff)]
    [InlineData(Roles.Staff, Terminal, Policies.UnitStaff)]
    [InlineData(Roles.ShiftLeader, Ship, Policies.UnitStaff, Policies.ShiftLeader, Policies.ShipShiftLeader)]
    [InlineData(Roles.ShiftLeader, Terminal, Policies.UnitStaff, Policies.ShiftLeader)]
    [InlineData(Roles.RouteManager, null, Policies.RouteManager)]
    public Task Each_column_in_the_matrix_gets_through_only_its_own_policies(
        string role, string? unitType, params string[] allowed) =>
        AssertGetsThroughOnlyAsync(User(role, unitType), allowed);

    // The staff policies decide the unit's data from unit_type and unit_id, so a token without them gets nothing.
    [Theory]
    [InlineData(Roles.Staff)]
    [InlineData(Roles.ShiftLeader)]
    public Task Staff_and_shift_leaders_without_a_unit_get_through_no_policy(string role) =>
        AssertGetsThroughOnlyAsync(User(role, unitType: null), allowed: []);

    // The unit does not replace the role. The route manager never has a unit, so without this the staff policies
    // could lose their role requirement and no other test would notice.
    [Theory]
    [InlineData(Roles.RouteManager, Ship, Policies.RouteManager)]
    [InlineData(Roles.RouteManager, Terminal, Policies.RouteManager)]
    [InlineData("Admin", Ship)]
    public Task A_role_outside_the_staff_columns_gets_no_staff_policy_even_with_a_unit(
        string role, string unitType, params string[] allowed) =>
        AssertGetsThroughOnlyAsync(User(role, unitType), allowed);

    // Everything that is not marked as open requires a logged-in user.
    [Fact]
    public async Task The_fallback_policy_requires_a_logged_in_user()
    {
        var policies = new ServiceCollection().AddLogging().AddAuthorizationPolicies().BuildServiceProvider()
            .GetRequiredService<IAuthorizationPolicyProvider>();

        var fallback = await policies.GetFallbackPolicyAsync();

        Assert.NotNull(fallback);
        var authorization = AuthorizationService();
        Assert.False((await authorization.AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()), fallback)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(User(Roles.Staff, Ship), fallback)).Succeeded);
    }

    private static readonly string[] AllPolicies =
        [Policies.UnitStaff, Policies.ShiftLeader, Policies.ShipShiftLeader, Policies.RouteManager];

    private static async Task AssertGetsThroughOnlyAsync(ClaimsPrincipal user, string[] allowed)
    {
        var authorization = AuthorizationService();
        foreach (var policy in AllPolicies)
        {
            var result = await authorization.AuthorizeAsync(user, policy);
            Assert.True(result.Succeeded == allowed.Contains(policy), policy);
        }
    }

    private static IAuthorizationService AuthorizationService() =>
        new ServiceCollection().AddLogging().AddAuthorizationPolicies().BuildServiceProvider()
            .GetRequiredService<IAuthorizationService>();

    // The claims as JwtBearer gives them from a token: role is the role claim, and unit_id is text.
    private static ClaimsPrincipal User(string role, string? unitType)
    {
        var claims = new List<Claim> { new("sub", "anvandare-1"), new("role", role) };
        if (unitType is not null)
        {
            claims.Add(new Claim("unit_type", unitType));
            claims.Add(new Claim("unit_id", "1"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer", "sub", "role"));
    }
}
