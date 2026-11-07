using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campanhas")]
[Authorize(Roles = "Gestor,Administrador")]
public class CampanhasController(
    ICampanhaService campanhaService,
    ICampanhaPublicacaoValidator publicacaoValidator,
    ICampanhaDesempenhoService desempenhoService) : ControllerBase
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

    [HttpGet("{id:guid}/desempenho")]
    [Authorize(Roles = nameof(PerfilUsuario.Administrador))]
    public async Task<IActionResult> Desempenho(Guid id, CancellationToken ct = default)
        => Ok(await desempenhoService.ObterDesempenhoAsync(id, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluido = await campanhaService.ExcluirAsync(id);
        return excluido ? NoContent() : throw CampanhaNaoEncontrada();
    }

    private static NaoEncontradoException CampanhaNaoEncontrada() =>
        new("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada.");
}
