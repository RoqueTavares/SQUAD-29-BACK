using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.Logs;
using RSIV.Application.Solicitacoes;
using RSIV.Application.Solicitacoes.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/solicitacoes")]
[Authorize]
public class SolicitacoesController(
    ISolicitacaoConsultaService consulta,
    ISolicitacaoDecisaoService decisao,
    ILogOperacaoService logOperacao) : ControllerBase
{
    [HttpGet]
    [RequerPermissao(Permissoes.CampanhasAprovar, Permissoes.CampanhasEnviarAprovacao)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null)
    {
        var resultado = await consulta.ListarAsync(page, pageSize, status, EhGestor(), UsuarioLogadoId());
        return Ok(resultado);
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.CampanhasAprovar, Permissoes.CampanhasEnviarAprovacao)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var detalhe = await consulta.ObterPorIdAsync(id, EhGestor(), UsuarioLogadoId());
        return Ok(detalhe);
    }

    [HttpPatch("{id:guid}/aprovar")]
    [RequerPermissao(Permissoes.CampanhasAprovar)]
    public async Task<IActionResult> Aprovar(Guid id)
    {
        await decisao.AprovarAsync(id, UsuarioLogadoId());
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaAprovada, "Solicitacao_Publicacao", id, UsuarioLogadoId());
        return Ok(await consulta.ObterPorIdAsync(id, EhGestor(), UsuarioLogadoId()));
    }

    [HttpPatch("{id:guid}/rejeitar")]
    [RequerPermissao(Permissoes.CampanhasAprovar)]
    public async Task<IActionResult> Rejeitar(Guid id, [FromBody] RejeitarSolicitacaoRequest request)
    {
        await decisao.RejeitarAsync(id, UsuarioLogadoId(), request);
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaRejeitada, "Solicitacao_Publicacao", id, UsuarioLogadoId());
        return Ok(await consulta.ObterPorIdAsync(id, EhGestor(), UsuarioLogadoId()));
    }

    // Quem pode decidir publicações (Administrador, Gestor ou perfil com campanhas.aprovar) enxerga todas as solicitações.
    private bool EhGestor() =>
        User.IsInRole("Gestor") || User.IsInRole("GESTOR") || User.IsInRole(nameof(PerfilUsuario.Administrador))
        || User.HasClaim(Permissoes.TipoClaim, Permissoes.CampanhasAprovar);

    private Guid UsuarioLogadoId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id)
            ? id
            : throw new NaoAutenticadoException("TOKEN_INVALIDO", "Token sem identificação do usuário.");
    }
}
