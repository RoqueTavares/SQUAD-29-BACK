using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campanhas/{campanhaId:guid}/restricoes")]
[Authorize]
public class RestricoesController(IRestricaoCampanhaService restricaoService) : ControllerBase
{
    [HttpGet]
    [RequerPermissao(Permissoes.CampanhasVer)]
    public async Task<IActionResult> Obter(Guid campanhaId)
    {
        var restricao = await restricaoService.ObterAsync(campanhaId);
        return Ok(restricao);
    }

    [HttpPost]
    [RequerPermissao(Permissoes.CampanhasEditar)]
    public async Task<IActionResult> Criar(Guid campanhaId, [FromBody] SalvarRestricaoRequest request)
    {
        var restricao = await restricaoService.CriarAsync(campanhaId, request);
        return CreatedAtAction(nameof(Obter), new { campanhaId }, restricao);
    }

    [HttpPut]
    [RequerPermissao(Permissoes.CampanhasEditar)]
    public async Task<IActionResult> Atualizar(Guid campanhaId, [FromBody] SalvarRestricaoRequest request)
    {
        var restricao = await restricaoService.AtualizarAsync(campanhaId, request);
        return Ok(restricao);
    }
}
