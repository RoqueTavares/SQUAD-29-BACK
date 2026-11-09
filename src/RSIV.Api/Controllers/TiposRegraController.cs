using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.TiposRegra;
using RSIV.Application.TiposRegra.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/tipos-regra")]
[Authorize]
public class TiposRegraController(ITipoRegraService tipoRegraService) : ControllerBase
{
    [HttpPost]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Criar([FromBody] CriarTipoRegraRequest request)
    {
        var tipo = await tipoRegraService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = tipo.Id }, tipo);
    }

    [HttpGet]
    [RequerPermissao(Permissoes.TiposGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool? ativo = null)
    {
        return Ok(await tipoRegraService.ListarAsync(page, pageSize, ativo));
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var tipo = await tipoRegraService.ObterPorIdAsync(id);
        return Ok(tipo);
    }

    [HttpPut("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarTipoRegraRequest request)
    {
        var tipo = await tipoRegraService.AtualizarAsync(id, request);
        return Ok(tipo);
    }

    [HttpDelete("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await tipoRegraService.ExcluirAsync(id);
        return NoContent();
    }
}
