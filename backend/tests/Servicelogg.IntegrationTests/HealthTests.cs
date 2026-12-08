using System.Net;

namespace Servicelogg.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class HealthTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Health_answers_200_without_login()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var response = await api.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
