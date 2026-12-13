using System.Net;
using System.Text;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Servicelogg.Api.Data.Seed;

namespace Servicelogg.IntegrationTests;

// The API's answers tell the browser how to treat them, whatever the status, and say nothing about the server
// (#17, MB-7.1, MB-7.2). The tests run in the environment Testing, which like production is not Development.
[Collection(DatabaseCollection.Name)]
public class SecurityHeadersTests(PostgresFixture postgres)
{
    [Fact]
    [Trait("Abuse", "MB-7.1")]
    public async Task Every_answer_has_the_security_headers()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var anonymous = api.CreateClient();
        var malin = await api.LoggedInAs(SeedAccounts.MalinLind);
        var ct = TestContext.Current.CancellationToken;

        HttpResponseMessage[] responses =
        [
            await anonymous.GetAsync("/health", ct),
            await anonymous.GetAsync("/api/problems", ct),
            await malin.GetAsync($"/api/problems/{Guid.NewGuid()}", ct),
            await malin.PostAsync("/api/problems", new StringContent("{}", Encoding.UTF8, "application/json"), ct),
        ];

        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.Unauthorized, HttpStatusCode.NotFound, HttpStatusCode.BadRequest],
            responses.Select(response => response.StatusCode));
        Assert.All(responses, response =>
        {
            Assert.Equal(["nosniff"], ValuesOf(response, "X-Content-Type-Options"));
            Assert.Equal(["DENY"], ValuesOf(response, "X-Frame-Options"));
            Assert.Equal(["no-referrer"], ValuesOf(response, "Referrer-Policy"));
            Assert.Equal(["max-age=31536000"], ValuesOf(response, "Strict-Transport-Security"));
            Assert.Empty(ValuesOf(response, "X-Powered-By"));
        });
    }

    // TestServer answers the tests, not Kestrel, so the Server header is tested in Kestrel's options.
    [Fact]
    [Trait("Abuse", "MB-7.2")]
    public async Task Kestrel_sends_no_server_header()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var kestrel = api.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;

        Assert.False(kestrel.AddServerHeader);
    }

    private static IEnumerable<string> ValuesOf(HttpResponseMessage response, string header) =>
        response.Headers.TryGetValues(header, out var values) ? values : [];
}
