using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Lojas;
using RSIV.Application.Lojas.DTOs;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/lojas")]
[Authorize(Roles = nameof(PerfilUsuario.Administrador))]
public class LojasController(ILojaService lojaService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarLojaRequest request)
    {
        var loja = await lojaService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = loja.Id }, loja);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] Guid? grupoId = null)
    {
        return Ok(await lojaService.ListarAsync(page, pageSize, grupoId));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var loja = await lojaService.ObterPorIdAsync(id);
        return loja is null ? throw LojaNaoEncontrada() : Ok(loja);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarLojaRequest request)
    {
        var loja = await lojaService.AtualizarAsync(id, request);
        return loja is null ? throw LojaNaoEncontrada() : Ok(loja);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluida = await lojaService.ExcluirAsync(id);
        return excluida ? NoContent() : throw LojaNaoEncontrada();
    }

    private static NaoEncontradoException LojaNaoEncontrada() =>
        new("LOJA_NAO_ENCONTRADA", "Loja não encontrada.");
}
