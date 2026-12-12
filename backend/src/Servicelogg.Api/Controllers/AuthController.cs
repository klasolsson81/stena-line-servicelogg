using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.Api.Setup;

namespace Servicelogg.Api.Controllers;

// Login, refresh and logout are open without an access token. Each client has one limit for the three together,
// RateLimit:Auth in appsettings.json (#45).
[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitSetup.AuthPolicy)]
public class AuthController(IAuthService authService) : ControllerBase
{
    // Open without a token. An unknown e-mail, a wrong password and a locked account give the same 401.
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request)
    {
        var token = await authService.LoginAsync(request.Email, request.Password);
        return token is null
            ? Problem(title: "Fel e-post eller lösenord.", statusCode: StatusCodes.Status401Unauthorized)
            : Ok(token);
    }

    // Open without an access token, which may have expired: the refresh token shows who calls. An unknown, expired,
    // used or revoked token gets the same 401.
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Refresh(RefreshRequest request, CancellationToken cancellationToken)
    {
        var tokens = await authService.RefreshAsync(request.RefreshToken, cancellationToken);
        return tokens is null
            ? Problem(
                title: "Inloggningen gäller inte längre. Logga in igen.",
                statusCode: StatusCodes.Status401Unauthorized)
            : Ok(tokens);
    }

    // 204 also for an unknown or already revoked token: afterwards the token does not work either way, and the answer
    // does not tell if it existed.
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }
}
