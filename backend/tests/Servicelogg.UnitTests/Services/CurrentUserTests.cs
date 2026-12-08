using System.Security.Claims;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;

namespace Servicelogg.UnitTests.Services;

public class CurrentUserTests
{
    [Theory]
    [InlineData("Ship", UnitType.Ship)]
    [InlineData("Terminal", UnitType.Terminal)]
    public void From_reads_the_user_the_role_and_the_unit_from_the_claims(string unitType, UnitType expected)
    {
        var user = CurrentUser.From(Principal(
            ("sub", "anvandare-1"), ("role", Roles.Staff), ("unit_type", unitType), ("unit_id", "2")));

        Assert.Equal(new CurrentUser("anvandare-1", Roles.Staff, new Unit(expected, 2)), user);
    }

    [Fact]
    public void A_route_manager_has_no_unit()
    {
        var user = CurrentUser.From(Principal(("sub", "anvandare-1"), ("role", Roles.RouteManager)));

        Assert.Null(user.Unit);
    }

    // The token is signed, so the claims cannot be wrong. If they still are, the user gets no unit and sees nothing.
    [Theory]
    [InlineData("Boat", "2")]
    [InlineData("ship", "2")]
    [InlineData("Ship, Terminal", "2")]
    [InlineData("1", "2")]
    [InlineData("Ship", "två")]
    [InlineData("Ship", "-1")]
    [InlineData("Ship", "0")]
    [InlineData("Ship", "")]
    [InlineData("Ship", null)]
    [InlineData(null, "2")]
    public void A_unit_that_is_not_a_known_type_with_a_number_gives_no_unit(string? unitType, string? unitId)
    {
        var claims = new List<(string, string)> { ("sub", "anvandare-1"), ("role", Roles.Staff) };
        if (unitType is not null)
        {
            claims.Add(("unit_type", unitType));
        }

        if (unitId is not null)
        {
            claims.Add(("unit_id", unitId));
        }

        var user = CurrentUser.From(Principal([.. claims]));

        Assert.Null(user.Unit);
    }

    // TokenService writes one unit. Two types or two ids do not say which one, so neither counts.
    [Theory]
    [InlineData("unit_type", "Terminal")]
    [InlineData("unit_id", "3")]
    public void A_token_with_two_values_for_the_unit_gives_no_unit(string claim, string secondValue)
    {
        var user = CurrentUser.From(Principal(
            ("sub", "anvandare-1"), ("role", Roles.Staff), ("unit_type", "Ship"), ("unit_id", "2"),
            (claim, secondValue)));

        Assert.Null(user.Unit);
    }

    private static ClaimsPrincipal Principal(params (string Type, string Value)[] claims) =>
        new(new ClaimsIdentity(claims.Select(claim => new Claim(claim.Type, claim.Value)), "Bearer", "sub", "role"));
}
