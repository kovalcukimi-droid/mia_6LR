using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Auth;
using MIA_API_4LR.Services;

namespace MIA_API_4LR.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        return (await _authService.RegisterAsync(dto)).ToActionResult();
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        return (await _authService.LoginAsync(dto)).ToActionResult();
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> Refresh(RefreshTokenRequestDto dto)
    {
        return (await _authService.RefreshAsync(dto)).ToActionResult();
    }
}
