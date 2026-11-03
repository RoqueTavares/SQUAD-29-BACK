using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.GruposLojas;
using RSIV.Application.GruposLojas.DTOs;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/grupos-lojas")]
[Authorize(Roles = nameof(PerfilUsuario.Administrador))]
public class GruposLojasController(IGrupoLojasService grupoLojasService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarGrupoLojasRequest request)
    {
        var grupo = await grupoLojasService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = grupo.Id }, grupo);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return Ok(await grupoLojasService.ListarAsync(page, pageSize));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var grupo = await grupoLojasService.ObterPorIdAsync(id);
        return grupo is null ? throw GrupoNaoEncontrado() : Ok(grupo);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(
        Guid id,
        [FromBody] AtualizarGrupoLojasRequest request)
    {
        var grupo = await grupoLojasService.AtualizarAsync(id, request);
        return grupo is null ? throw GrupoNaoEncontrado() : Ok(grupo);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluido = await grupoLojasService.ExcluirAsync(id);
        return excluido ? NoContent() : throw GrupoNaoEncontrado();
    }

    private static NaoEncontradoException GrupoNaoEncontrado() =>
        new("GRUPO_NAO_ENCONTRADO", "Grupo de lojas não encontrado.");
}
