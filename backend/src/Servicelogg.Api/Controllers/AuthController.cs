using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Controllers;

[ApiController]
[Route("api/auth")]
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
}
