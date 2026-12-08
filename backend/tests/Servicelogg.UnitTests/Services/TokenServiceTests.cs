using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;

namespace Servicelogg.UnitTests.Services;

public class TokenServiceTests
{
    // 08:00 in Stockholm.
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 7, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider time = new(Now);
    private readonly TokenService tokens;

    public TokenServiceTests()
    {
        var options = new JwtOptions
        {
            Issuer = "servicelogg-test",
            Audience = "servicelogg-test",
            Key = new string('k', 32),
        };
        tokens = new TokenService(Options.Create(options), time);
    }

    [Fact]
    public void A_user_on_a_ship_gets_unit_type_Ship_and_the_ships_id()
    {
        var user = new AppUser { DisplayName = "Malin Lind", ShipId = 3 };

        var token = Read(tokens.CreateAccessToken(user, Roles.Staff));

        Assert.Equal(user.Id, token.Subject);
        Assert.Equal(Roles.Staff, token.GetClaim("role").Value);
        Assert.Equal("Ship", token.GetClaim("unit_type").Value);
        Assert.Equal(3, token.GetPayloadValue<int>("unit_id"));
    }

    [Fact]
    public void A_user_in_a_terminal_gets_unit_type_Terminal_and_the_terminals_id()
    {
        var user = new AppUser { DisplayName = "Karin Sjö", TerminalId = 3 };

        var token = Read(tokens.CreateAccessToken(user, Roles.ShiftLeader));

        Assert.Equal(Roles.ShiftLeader, token.GetClaim("role").Value);
        Assert.Equal("Terminal", token.GetClaim("unit_type").Value);
        Assert.Equal(3, token.GetPayloadValue<int>("unit_id"));
    }

    [Fact]
    public void A_route_manager_gets_no_unit()
    {
        var token = Read(tokens.CreateAccessToken(new AppUser { DisplayName = "Eva Nyman" }, Roles.RouteManager));

        Assert.Equal(["aud", "exp", "iat", "iss", "nbf", "role", "sub"], token.Claims.Select(c => c.Type).Order());
    }

    [Fact]
    public void The_token_is_valid_from_now_and_expires_15_minutes_later()
    {
        var accessToken = tokens.CreateAccessToken(new AppUser { DisplayName = "Malin Lind", ShipId = 1 }, Roles.Staff);

        var token = Read(accessToken);
        Assert.Equal(Now.AddMinutes(15), accessToken.ExpiresAt);
        Assert.Equal(Now.UtcDateTime, token.IssuedAt);
        Assert.Equal(Now.UtcDateTime, token.ValidFrom);
        Assert.Equal(Now.AddMinutes(15).UtcDateTime, token.ValidTo);
        Assert.Equal("HS256", token.Alg);
    }

    // A JWT has its times in whole seconds, so expiresAt is cut to the same second as exp.
    [Fact]
    public void ExpiresAt_is_the_same_moment_as_exp_when_the_clock_has_milliseconds()
    {
        time.Advance(TimeSpan.FromMilliseconds(750));

        var accessToken = tokens.CreateAccessToken(new AppUser { DisplayName = "Malin Lind", ShipId = 1 }, Roles.Staff);

        Assert.Equal(Now.AddMinutes(15), accessToken.ExpiresAt);
        Assert.Equal(accessToken.ExpiresAt.UtcDateTime, Read(accessToken).ValidTo);
    }

    private static JsonWebToken Read(AccessToken accessToken) => new(accessToken.Token);
}
