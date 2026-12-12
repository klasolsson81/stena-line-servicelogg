using System.Buffers.Text;
using System.Security.Cryptography;
using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class RefreshRequestTests
{
    // MVC writes the action's arguments to the log on Trace, and a record's ToString includes every property.
    [Fact]
    public void ToString_never_shows_the_refresh_token()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

        var text = new RefreshRequest(token).ToString();

        Assert.DoesNotContain(token, text);
    }
}
