using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class LoginRequestTests
{
    // MVC writes the action's arguments to the log on Trace, and a record's ToString includes every property.
    [Fact]
    public void ToString_never_shows_the_password()
    {
        var request = new LoginRequest("malin.lind@servicelogg.test", "Hemligt-losen-123");

        var text = request.ToString();

        Assert.DoesNotContain("Hemligt-losen-123", text);
    }
}
