using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campanhas")]
[Authorize(Roles = "Gestor,Administrador")]
[EnableRateLimiting(SegurancaExtensions.PoliticaGeral)]
public class CampanhasController(
    ICampanhaService campanhaService,
    ICampanhaPublicacaoValidator publicacaoValidator,
    ICampanhaVouchersService vouchersService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarCampanhaRequest request)
    {
        var campanha = await campanhaService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = campanha.Id }, campanha);
    }

    [HttpGet]
    [Authorize(Roles = nameof(PerfilUsuario.Administrador))]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        [FromQuery] string? situacao = null)
    {
        var result = await campanhaService.ListarAsync(page, pageSize, status, situacao);
        return Ok(result);
    }

    [HttpGet("{id:guid}/pendencias")]
    [Authorize(Roles = "Gestor,Administrador")]
    public async Task<IActionResult> Pendencias(Guid id)
    {
        var pendencias = await publicacaoValidator.ValidarAsync(id);
        return Ok(pendencias);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var campanha = await campanhaService.ObterPorIdAsync(id) ?? throw CampanhaNaoEncontrada();
        return Ok(campanha);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarCampanhaRequest request)
    {
        var campanha = await campanhaService.AtualizarAsync(id, request) ?? throw CampanhaNaoEncontrada();
        return Ok(campanha);
    }

    // B36: lista vouchers da campanha. Administrador vê todos; Gestor só suas campanhas.
    [HttpGet("{id:guid}/vouchers")]
    [Authorize(Roles = "Administrador,Gestor")]
    public async Task<IActionResult> ListarVouchers(
        Guid id,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        Guid.TryParse(sub, out var gestorId);
        var isAdmin = User.IsInRole(nameof(PerfilUsuario.Administrador));
        return Ok(await vouchersService.ListarVouchersDaCampanhaAsync(
            id, gestorId == Guid.Empty ? null : gestorId, isAdmin, status, page, pageSize, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluido = await campanhaService.ExcluirAsync(id);
        return excluido ? NoContent() : throw CampanhaNaoEncontrada();
    }

    private static NaoEncontradoException CampanhaNaoEncontrada() =>
        new("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada.");
}
