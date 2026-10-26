using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Auth;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await authService.LoginAsync(new LoginCommand(request.Email, request.Senha))
            ?? throw new NaoAutenticadoException("CREDENCIAIS_INVALIDAS", "Email ou senha inválidos.");

        return Ok(result);
    }
}

public record LoginRequest(string Email, string Senha);
