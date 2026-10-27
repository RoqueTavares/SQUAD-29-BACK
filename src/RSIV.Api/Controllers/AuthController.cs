using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Application.Auth;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting(SegurancaExtensions.PoliticaAutenticacao)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var sessao = await authService.LoginAsync(new LoginCommand(request.Email, request.Senha))
            ?? throw new NaoAutenticadoException("CREDENCIAIS_INVALIDAS", "Email ou senha inválidos.");

        DefinirCookies(sessao);
        return Ok(sessao.Resultado);
    }

    [HttpPost("refresh")]
    [EnableRateLimiting(SegurancaExtensions.PoliticaAutenticacao)]
    public async Task<IActionResult> Refresh()
    {
        var refreshToken = Request.Cookies[CookiesAutenticacao.RefreshToken];
        if (string.IsNullOrEmpty(refreshToken))
            throw new NaoAutenticadoException("SESSAO_AUSENTE", "Sessão ausente ou expirada.");

        var sessao = await authService.RenovarAsync(refreshToken);

        DefinirCookies(sessao);
        return Ok(sessao.Resultado);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await authService.RevogarAsync(Request.Cookies[CookiesAutenticacao.RefreshToken]);

        RemoverCookies();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var usuario = Guid.TryParse(sub, out var id)
            ? await authService.ObterUsuarioAsync(id)
            : null;

        return usuario is null
            ? throw new NaoAutenticadoException("NAO_AUTENTICADO", "Token de acesso ausente, inválido ou expirado.")
            : Ok(usuario);
    }

    private void DefinirCookies(SessaoAutenticada sessao)
    {
        Response.Cookies.Append(
            CookiesAutenticacao.AccessToken,
            sessao.AccessToken,
            CookiesAutenticacao.Opcoes(CookiesAutenticacao.CaminhoAccessToken, sessao.Resultado.AccessTokenExpiraEm));

        Response.Cookies.Append(
            CookiesAutenticacao.RefreshToken,
            sessao.RefreshToken,
            CookiesAutenticacao.Opcoes(CookiesAutenticacao.CaminhoRefreshToken, sessao.RefreshTokenExpiraEm));
    }

    private void RemoverCookies()
    {
        Response.Cookies.Delete(CookiesAutenticacao.AccessToken, CookiesAutenticacao.Opcoes(CookiesAutenticacao.CaminhoAccessToken));
        Response.Cookies.Delete(CookiesAutenticacao.RefreshToken, CookiesAutenticacao.Opcoes(CookiesAutenticacao.CaminhoRefreshToken));
    }
}

public record LoginRequest(string Email, string Senha);
