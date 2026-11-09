using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campanhas/{campanhaId:guid}/regras")]
[Authorize]
public class RegrasController(ICampanhaRegraService regraService) : ControllerBase
{
    [HttpGet]
    [RequerPermissao(Permissoes.CampanhasVer)]
    public async Task<IActionResult> Listar(Guid campanhaId)
    {
        var regras = await regraService.ListarAsync(campanhaId);
        return Ok(regras);
    }

    [HttpPost]
    [RequerPermissao(Permissoes.CampanhasEditar)]
    public async Task<IActionResult> Adicionar(Guid campanhaId, [FromBody] SalvarRegraRequest request)
    {
        var regra = await regraService.AdicionarAsync(campanhaId, request);
        return CreatedAtAction(nameof(Listar), new { campanhaId }, regra);
    }

    [HttpPut("{regraId:guid}")]
    [RequerPermissao(Permissoes.CampanhasEditar)]
    public async Task<IActionResult> Atualizar(Guid campanhaId, Guid regraId, [FromBody] SalvarRegraRequest request)
    {
        var regra = await regraService.AtualizarAsync(campanhaId, regraId, request);
        return Ok(regra);
    }
}
