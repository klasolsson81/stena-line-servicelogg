namespace Servicelogg.Api.Dtos;

public record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt, string RefreshToken);
