using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Data;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Dtos;

namespace Servicelogg.IntegrationTests;

// Runs the whole API in memory, in the environment Testing, against the given database and with a fake clock.
// The API migrates and seeds the database when it starts, at the first CreateClient(), Services or StartServer().
public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    public const string FrontendOrigin = "https://frontend.servicelogg.test";

    // 09:00 in Stockholm. A fixed start gives the same seed in every run.
    public static readonly DateTimeOffset StartTime = new(2026, 11, 16, 8, 0, 0, TimeSpan.Zero);

    // Made for each test run, so that no signing key is stored anywhere, not even one for the tests.
    private static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    public FakeTimeProvider Time { get; } = new(StartTime);

    // Settings for a single test, for example Seed:ResetDemoData. They are read when the API starts.
    public Dictionary<string, string> Settings { get; } = [];

    // Services for a single test, for example a spy that replaces one of the API's services.
    public Action<IServiceCollection> TestServices { get; init; } = _ => { };

    public async Task<T> QueryDatabaseAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    // Logs in through POST /api/auth/login, as the frontend does, and returns a client that sends the access token.
    public async Task<HttpClient> LoggedInAs(string email)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new { email, password = SeedAccounts.Password }, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(TestContext.Current.CancellationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program.cs reads the settings while it registers the services, before ConfigureAppConfiguration would
        // apply. UseSetting reaches it in time, because the factory passes them to Program as command-line arguments.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Frontend:Origin", FrontendOrigin);
        builder.UseSetting("Jwt:Key", SigningKey);

        // Far above the calls of any test, so that only the tests of each limit reach it (#45, #57).
        builder.UseSetting("RateLimit:Auth:PermitLimit", "1000");
        builder.UseSetting("RateLimit:Public:PermitLimit", "1000");
        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
            TestServices(services);
        });

        // The container only checks lifetimes and missing registrations in Development, and Testing is not Development.
        builder.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
    }
}
