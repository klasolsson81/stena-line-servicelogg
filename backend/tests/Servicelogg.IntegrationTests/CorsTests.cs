using Microsoft.Net.Http.Headers;

namespace Servicelogg.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class CorsTests(PostgresFixture postgres)
{
    [Fact]
    public async Task The_frontend_origin_gets_the_cors_header()
    {
        var response = await GetHealthFromAsync(ApiFactory.FrontendOrigin);

        var allowedOrigin = Assert.Single(response.Headers.GetValues(HeaderNames.AccessControlAllowOrigin));
        Assert.Equal(ApiFactory.FrontendOrigin, allowedOrigin);
    }

    [Fact]
    public async Task Another_origin_gets_no_cors_header()
    {
        var response = await GetHealthFromAsync("https://annan-sajt.test");

        Assert.False(response.Headers.Contains(HeaderNames.AccessControlAllowOrigin));
    }

    private async Task<HttpResponseMessage> GetHealthFromAsync(string origin)
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add(HeaderNames.Origin, origin);

        return await api.CreateClient().SendAsync(request);
    }
}
