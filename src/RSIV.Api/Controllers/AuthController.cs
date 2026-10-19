using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Auth;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await authService.LoginAsync(new LoginCommand(request.Email, request.Senha));

        if (result is null)
            return Unauthorized(new { message = "Email ou senha inválidos." });

        return Ok(result);
    }
}

public record LoginRequest(string Email, string Senha);
