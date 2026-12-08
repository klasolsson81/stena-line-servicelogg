using Microsoft.Extensions.Options;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class RefreshTokenService : IRefreshTokenService
{
    public RefreshTokenService(
        IRefreshTokenRepository repository, IOptions<RefreshTokenOptions> options, TimeProvider timeProvider)
    {
    }

    public Task<string> IssueAsync(string userId) => throw new NotImplementedException();

    public Task<RotatedRefreshToken?> RotateAsync(string refreshToken) => throw new NotImplementedException();

    public Task RevokeAsync(string refreshToken) => throw new NotImplementedException();
}
