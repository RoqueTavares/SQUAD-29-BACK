using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campanhas")]
[Authorize]
public class CampanhasController(ICampanhaService campanhaService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarCampanhaRequest request)
    {
        var campanha = await campanhaService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = campanha.Id }, campanha);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null)
    {
        var result = await campanhaService.ListarAsync(page, pageSize, status);
        return Ok(result);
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

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Gestor,Administrador")]
    public async Task<IActionResult> AlterarStatus(Guid id, [FromBody] AlterarStatusRequest request)
    {
        var campanha = await campanhaService.AlterarStatusAsync(id, request) ?? throw CampanhaNaoEncontrada();
        return Ok(campanha);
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
