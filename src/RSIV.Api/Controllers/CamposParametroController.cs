using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.CamposParametro;
using RSIV.Application.CamposParametro.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campos-parametro")]
[Authorize]
public class CamposParametroController(ICampoParametroService campoParametroService) : ControllerBase
{
    [HttpPost]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Criar([FromBody] CriarCampoParametroRequest request)
    {
        var campo = await campoParametroService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = campo.Id }, campo);
    }

    [HttpGet]
    [RequerPermissao(Permissoes.TiposGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] Guid? tipoRegraId = null)
    {
        return Ok(await campoParametroService.ListarAsync(page, pageSize, tipoRegraId));
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var campo = await campoParametroService.ObterPorIdAsync(id);
        return Ok(campo);
    }

    [HttpPut("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarCampoParametroRequest request)
    {
        var campo = await campoParametroService.AtualizarAsync(id, request);
        return Ok(campo);
    }

    [HttpDelete("{id:guid}")]
    [RequerPermissao(Permissoes.TiposGerenciar)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await campoParametroService.ExcluirAsync(id);
        return NoContent();
    }
}
