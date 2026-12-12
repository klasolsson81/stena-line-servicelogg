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

    // The policies read the unit as CurrentUser does. A unit that it cannot read would get through a policy and then
    // fail in the service with a 500.
    [Theory]
    [InlineData("unit_type", Ship, "unit_id", "abc")]
    [InlineData("unit_type", Ship, "unit_id", "-1")]
    [InlineData("unit_type", Ship, "unit_id", "")]
    [InlineData("unit_type", Ship, "unit_id", "0")]
    [InlineData("unit_type", Ship, "unit_type", Terminal, "unit_id", "1")]
    [InlineData("unit_type", Ship, "unit_id", "1", "unit_id", "2")]
    public Task A_unit_that_CurrentUser_cannot_read_gets_through_no_staff_policy(params string[] unitClaims) =>
        AssertGetsThroughOnlyAsync(
            Principal([("sub", "anvandare-1"), ("role", Roles.ShiftLeader), .. Pairs(unitClaims)]), allowed: []);

    // Everything that is not marked as open requires a logged-in user.
    [Fact]
    public async Task The_fallback_policy_requires_a_logged_in_user()
    {
        var fallback = await FallbackPolicyAsync();

        var authorization = AuthorizationService();
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        Assert.False((await authorization.AuthorizeAsync(anonymous, fallback)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(User(Roles.Staff, Ship), fallback)).Succeeded);
    }

    // CurrentUser reads the user's id and role from every token that gets in. Without exactly one of each, the request
    // gets 403 here instead of a 500 later, also on the endpoints that need nothing but a login.
    [Theory]
    [InlineData("role", Roles.Staff)]
    [InlineData("sub", "anvandare-1")]
    [InlineData("sub", "", "role", Roles.Staff)]
    [InlineData("sub", "anvandare-1", "role", "Admin")]
    [InlineData("sub", "anvandare-1", "role", Roles.Staff, "role", Roles.RouteManager)]
    [InlineData("sub", "anvandare-1", "sub", "anvandare-2", "role", Roles.Staff)]
    public async Task A_token_without_one_id_and_one_known_role_gets_through_no_policy(params string[] claims)
    {
        var user = Principal([.. Pairs(claims), ("unit_type", Ship), ("unit_id", "1")]);

        Assert.False((await AuthorizationService().AuthorizeAsync(user, await FallbackPolicyAsync())).Succeeded);
        await AssertGetsThroughOnlyAsync(user, allowed: []);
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

    private static async Task<AuthorizationPolicy> FallbackPolicyAsync()
    {
        var policies = new ServiceCollection().AddLogging().AddAuthorizationPolicies().BuildServiceProvider()
            .GetRequiredService<IAuthorizationPolicyProvider>();
        var fallback = await policies.GetFallbackPolicyAsync();
        Assert.NotNull(fallback);
        return fallback;
    }

    private static IAuthorizationService AuthorizationService() =>
        new ServiceCollection().AddLogging().AddAuthorizationPolicies().BuildServiceProvider()
            .GetRequiredService<IAuthorizationService>();

    private static ClaimsPrincipal User(string role, string? unitType) => unitType is null
        ? Principal(("sub", "anvandare-1"), ("role", role))
        : Principal(("sub", "anvandare-1"), ("role", role), ("unit_type", unitType), ("unit_id", "1"));

    // The claims as JwtBearer gives them from a token: role is the role claim, and unit_id is text.
    private static ClaimsPrincipal Principal(params (string Type, string Value)[] claims) =>
        new(new ClaimsIdentity(claims.Select(claim => new Claim(claim.Type, claim.Value)), "Bearer", "sub", "role"));

    // "type", "value", "type", "value" ... as claims, so that a theory can give a token any claims.
    private static IEnumerable<(string Type, string Value)> Pairs(string[] typesAndValues) =>
        typesAndValues.Chunk(2).Select(pair => (pair[0], pair[1]));
}
