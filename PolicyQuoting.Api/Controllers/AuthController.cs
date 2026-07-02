using Microsoft.AspNetCore.Mvc;
using PolicyQuoting.Api.Dtos;
using PolicyQuoting.Api.Services;

namespace PolicyQuoting.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<RegisteredUserResponse>> Register(RegisterRequest request)
    {
        var user = await _authService.RegisterAsync(request);
        return CreatedAtAction(nameof(Register), RegisteredUserResponse.FromEntity(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(new LoginResponse { Token = result.Token, ExpiresAt = result.ExpiresAt });
    }
}
