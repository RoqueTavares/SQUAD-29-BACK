using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campanhas/{campanhaId:guid}/restricoes")]
[Authorize(Roles = "Gestor,Administrador")]
public class RestricoesController(IRestricaoCampanhaService restricaoService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obter(Guid campanhaId)
    {
        var restricao = await restricaoService.ObterAsync(campanhaId);
        return Ok(restricao);
    }

    [HttpPost]
    public async Task<IActionResult> Criar(Guid campanhaId, [FromBody] SalvarRestricaoRequest request)
    {
        var restricao = await restricaoService.CriarAsync(campanhaId, request);
        return CreatedAtAction(nameof(Obter), new { campanhaId }, restricao);
    }

    [HttpPut]
    public async Task<IActionResult> Atualizar(Guid campanhaId, [FromBody] SalvarRestricaoRequest request)
    {
        var restricao = await restricaoService.AtualizarAsync(campanhaId, request);
        return Ok(restricao);
    }
}
