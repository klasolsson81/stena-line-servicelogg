using System.Net;
using Microsoft.Net.Http.Headers;

namespace Servicelogg.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class CorsTests(PostgresFixture postgres)
{
    [Fact]
    public async Task The_frontend_origin_gets_the_cors_header()
    {
        using var request = HealthRequest(HttpMethod.Get, ApiFactory.FrontendOrigin);

        var response = await SendAsync(request);

        Assert.Equal([ApiFactory.FrontendOrigin], ValuesOf(response, HeaderNames.AccessControlAllowOrigin));
    }

    [Fact]
    public async Task Another_origin_gets_no_cors_header()
    {
        using var request = HealthRequest(HttpMethod.Get, "https://annan-sajt.test");

        var response = await SendAsync(request);

        Assert.Empty(ValuesOf(response, HeaderNames.AccessControlAllowOrigin));
    }

    // The browser asks with OPTIONS first, because the frontend sends JSON in a POST.
    [Fact]
    public async Task A_preflight_from_the_frontend_allows_a_post_with_json()
    {
        using var request = HealthRequest(HttpMethod.Options, ApiFactory.FrontendOrigin);
        request.Headers.Add(HeaderNames.AccessControlRequestMethod, "POST");
        request.Headers.Add(HeaderNames.AccessControlRequestHeaders, "content-type");

        var response = await SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([ApiFactory.FrontendOrigin], ValuesOf(response, HeaderNames.AccessControlAllowOrigin));
        Assert.Equal(["POST"], ValuesOf(response, HeaderNames.AccessControlAllowMethods));
        Assert.Equal(["content-type"], ValuesOf(response, HeaderNames.AccessControlAllowHeaders));
    }

    // The browser sends the preflight without the token. If the fallback policy answered it with 401, the frontend
    // could never send its token in the request that follows.
    [Fact]
    public async Task A_preflight_to_an_endpoint_that_needs_a_token_is_answered_without_one()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/problems");
        request.Headers.Add(HeaderNames.Origin, ApiFactory.FrontendOrigin);
        request.Headers.Add(HeaderNames.AccessControlRequestMethod, "POST");
        request.Headers.Add(HeaderNames.AccessControlRequestHeaders, "authorization,content-type");

        var response = await SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([ApiFactory.FrontendOrigin], ValuesOf(response, HeaderNames.AccessControlAllowOrigin));
        Assert.Equal(["authorization,content-type"], ValuesOf(response, HeaderNames.AccessControlAllowHeaders));
    }

    private static HttpRequestMessage HealthRequest(HttpMethod method, string origin)
    {
        var request = new HttpRequestMessage(method, "/health");
        request.Headers.Add(HeaderNames.Origin, origin);
        return request;
    }

    private static string[] ValuesOf(HttpResponseMessage response, string header) =>
        response.Headers.TryGetValues(header, out var values) ? [.. values] : [];

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        return await api.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
    }
}
