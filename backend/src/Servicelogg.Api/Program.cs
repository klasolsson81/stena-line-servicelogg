using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Setup;

const long MaxRequestBodyBytes = 1024 * 1024;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = MaxRequestBodyBytes;

    // Server: Kestrel would tell anyone which server the API runs (MB-7.2).
    options.AddServerHeader = false;
});

// The controllers read an enum only from one of its names. OpenAPI builds its schemas from the HTTP JSON options, and
// there JsonStringEnumConverter describes each enum with its names, the same names that the controllers accept.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new EnumNameConverter()));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddErrorHandling();
builder.Services.AddFrontendCors(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddAuth();
builder.Services.AddAuthorizationPolicies();
builder.Services.AddRateLimits();
builder.Services.AddProblems();
builder.Services.AddRecurringProblems();
builder.Services.AddArchive();
builder.Services.AddUnits();
builder.Services.AddMeasures();
builder.Services.AddHandoverNotes();
builder.Services.AddPassengerMessages();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddPublicDepartures();

var app = builder.Build();

// ValidateOnStart would first run in app.Run(). A deploy without Jwt__Key must stop before it migrates the database.
app.Services.GetRequiredService<IStartupValidator>().Validate();
await app.MigrateAndSeedDatabaseAsync();

// First, so that everything after it sees the client's address and not the platform's proxy (#45).
app.UseForwardedHeaders();
app.UseSecurityHeaders();
app.UseErrorHandling();
app.UseCors();

// After CORS, so that a 429 has the CORS header. Before the token is validated, so that a call over the limit costs as
// little as possible. Two things keep the browser's preflight from being counted, each on its own: UseCors answers
// every preflight before it gets here, and neither AuthController nor PublicDeparturesController has [EnableCors], so
// the routing does not give a preflight the endpoint with the limit.
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health").WithMetadata(new HttpMethodMetadata(["GET", "HEAD"])).AllowAnonymous();
app.MapControllers();

app.Run();
