using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Servicelogg.IntegrationTests;

public static class Problems
{
    // The trace id differs between two calls. Everything else in the ProblemDetails must be the same.
    public static async Task<(string? ContentType, string Body)> WithoutTraceIdAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);
        problem!.Remove("traceId");
        return (response.Content.Headers.ContentType?.ToString(), problem.ToJsonString());
    }
}
