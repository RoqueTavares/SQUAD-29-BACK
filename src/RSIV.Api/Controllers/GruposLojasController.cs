using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.GruposLojas;
using RSIV.Application.GruposLojas.DTOs;
using RSIV.Application.Logs;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/grupos-lojas")]
[Authorize]
public class GruposLojasController(IGrupoLojasService grupoLojasService, ILogOperacaoService logOperacao) : ControllerBase
{
    [HttpPost]
    [RequerPermissao(Permissoes.LojasGerenciar)]
    public async Task<IActionResult> Criar([FromBody] CriarGrupoLojasRequest request)
    {
        var grupo = await grupoLojasService.CriarAsync(request);
        await logOperacao.RegistrarAsync(OperacaoLog.GrupoLojasCriado, "GrupoLojas", grupo.Id, User.ParaAtor().Id, grupo.Nome);
        return CreatedAtAction(nameof(ObterPorId), new { id = grupo.Id }, grupo);
    }

    [HttpGet]
    [RequerPermissao(Permissoes.LojasGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return Ok(await grupoLojasService.ListarAsync(page, pageSize));
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.LojasGerenciar, Permissoes.CampanhasCriar, Permissoes.CampanhasEditar, Permissoes.CampanhasVer, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var grupo = await grupoLojasService.ObterPorIdAsync(id);
        return grupo is null ? throw GrupoNaoEncontrado() : Ok(grupo);
    }

    [HttpPut("{id:guid}")]
    [RequerPermissao(Permissoes.LojasGerenciar)]
    public async Task<IActionResult> Atualizar(
        Guid id,
        [FromBody] AtualizarGrupoLojasRequest request)
    {
        var grupo = await grupoLojasService.AtualizarAsync(id, request) ?? throw GrupoNaoEncontrado();
        await logOperacao.RegistrarAsync(OperacaoLog.GrupoLojasAtualizado, "GrupoLojas", id, User.ParaAtor().Id, grupo.Nome);
        return Ok(grupo);
    }

    [HttpDelete("{id:guid}")]
    [RequerPermissao(Permissoes.LojasGerenciar)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluido = await grupoLojasService.ExcluirAsync(id);
        if (!excluido) throw GrupoNaoEncontrado();
        await logOperacao.RegistrarAsync(OperacaoLog.GrupoLojasExcluido, "GrupoLojas", id, User.ParaAtor().Id);
        return NoContent();
    }

    private static NaoEncontradoException GrupoNaoEncontrado() =>
        new("GRUPO_NAO_ENCONTRADO", "Grupo de lojas não encontrado.");
}
