using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.TiposBeneficio;
using RSIV.Application.TiposBeneficio.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/tipos-beneficio")]
[Authorize]
public class TiposBeneficioController(ITipoBeneficioService tipoBeneficioService) : ControllerBase
{
    [HttpPost]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Criar([FromBody] CriarTipoBeneficioRequest request)
    {
        var tipo = await tipoBeneficioService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = tipo.Id }, tipo);
    }

    [HttpGet]
    [RequerPermissao(Permissoes.TiposGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool? ativo = null)
    {
        return Ok(await tipoBeneficioService.ListarAsync(page, pageSize, ativo));
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var tipo = await tipoBeneficioService.ObterPorIdAsync(id);
        return Ok(tipo);
    }

    [HttpPut("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarTipoBeneficioRequest request)
    {
        var tipo = await tipoBeneficioService.AtualizarAsync(id, request);
        return Ok(tipo);
    }

    [HttpDelete("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await tipoBeneficioService.ExcluirAsync(id);
        return NoContent();
    }
}
