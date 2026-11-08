using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Solicitacoes;
using RSIV.Application.Solicitacoes.DTOs;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/solicitacoes")]
[Authorize(Roles = "Gestor,GESTOR,Administrador,ADMINISTRADOR")]
public class SolicitacoesController(
    ISolicitacaoConsultaService consulta,
    ISolicitacaoDecisaoService decisao) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null)
    {
        var resultado = await consulta.ListarAsync(page, pageSize, status, EhGestor(), UsuarioLogadoId());
        return Ok(resultado);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var detalhe = await consulta.ObterPorIdAsync(id, EhGestor(), UsuarioLogadoId());
        return Ok(detalhe);
    }

    [HttpPatch("{id:guid}/aprovar")]
    [Authorize(Roles = "Gestor,GESTOR")]
    public async Task<IActionResult> Aprovar(Guid id)
    {
        await decisao.AprovarAsync(id, UsuarioLogadoId());
        return Ok(await consulta.ObterPorIdAsync(id, EhGestor(), UsuarioLogadoId()));
    }

    [HttpPatch("{id:guid}/rejeitar")]
    [Authorize(Roles = "Gestor,GESTOR")]
    public async Task<IActionResult> Rejeitar(Guid id, [FromBody] RejeitarSolicitacaoRequest request)
    {
        await decisao.RejeitarAsync(id, UsuarioLogadoId(), request);
        return Ok(await consulta.ObterPorIdAsync(id, EhGestor(), UsuarioLogadoId()));
    }

    private bool EhGestor() => User.IsInRole("Gestor") || User.IsInRole("GESTOR");

    private Guid UsuarioLogadoId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id)
            ? id
            : throw new NaoAutenticadoException("TOKEN_INVALIDO", "Token sem identificação do usuário.");
    }
}
