namespace Servicelogg.Api.Services;

public record AccessToken(string Token, DateTimeOffset ExpiresAt);
