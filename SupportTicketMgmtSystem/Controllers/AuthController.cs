using Microsoft.AspNetCore.Mvc;
using SupportTicketMgmtSystem.DTOs;
using SupportTicketMgmtSystem.Services;

namespace SupportTicketMgmtSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var result = await _authService.Register(dto);
        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result.Data);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var data = await _authService.Login(dto);
        if (data == null)
            return Unauthorized(new { message = "Invalid email or password." });

        return Ok(data);
    }
}
