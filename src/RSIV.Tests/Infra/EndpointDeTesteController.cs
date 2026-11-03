using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;

namespace RSIV.Tests.Infra;

[ApiController]
[Route("api/teste/autenticacao")]
public class EndpointDeTesteController : ControllerBase
{
    [HttpGet("aplicacao")]
    [Authorize(Policy = SegurancaExtensions.PoliticaAplicacaoVendas)]
    public IActionResult Aplicacao() => Ok(new
    {
        nome = User.Identity?.Name,
        papel = User.FindFirstValue(ClaimTypes.Role)
    });

    [HttpGet("administrador")]
    [Authorize(Roles = "Administrador")]
    public IActionResult Administrador() => Ok();
}
