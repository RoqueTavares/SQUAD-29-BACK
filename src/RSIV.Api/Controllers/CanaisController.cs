using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Canais;
using RSIV.Application.Canais.DTOs;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/canais")]
[Authorize(Roles = nameof(PerfilUsuario.Administrador))]
public class CanaisController(ICanalService canalService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarCanalRequest request)
    {
        var canal = await canalService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = canal.Id }, canal);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return Ok(await canalService.ListarAsync(page, pageSize));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var canal = await canalService.ObterPorIdAsync(id);
        return canal is null ? throw CanalNaoEncontrado() : Ok(canal);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarCanalRequest request)
    {
        var canal = await canalService.AtualizarAsync(id, request);
        return canal is null ? throw CanalNaoEncontrado() : Ok(canal);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluido = await canalService.ExcluirAsync(id);
        return excluido ? NoContent() : throw CanalNaoEncontrado();
    }

    private static NaoEncontradoException CanalNaoEncontrado() =>
        new("CANAL_NAO_ENCONTRADO", "Canal não encontrado.");
}
