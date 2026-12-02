using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Logs;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/campanhas")]
[Authorize]
[EnableRateLimiting(SegurancaExtensions.PoliticaGeral)]
public class CampanhasController(
    ICampanhaService campanhaService,
    ICampanhaPublicacaoValidator publicacaoValidator,
    ICampanhaVouchersService vouchersService,
    ICampanhaDesempenhoService desempenhoService,
    ILogOperacaoService logOperacao) : ControllerBase
{
    [HttpPost]
    [RequerPermissao(Permissoes.CampanhasCriar)]
    public async Task<IActionResult> Criar([FromBody] CriarCampanhaRequest request)
    {
        var usuarioId = UsuarioLogadoId();
        var campanha = await campanhaService.CriarAsync(request, usuarioId);
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaCriada, "Campanha", campanha.Id, usuarioId, campanha.Nome);
        return CreatedAtAction(nameof(ObterPorId), new { id = campanha.Id }, campanha);
    }

    [HttpGet]
    [RequerPermissao(Permissoes.CampanhasVer)]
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
    [RequerPermissao(Permissoes.CampanhasVer)]
    public async Task<IActionResult> Pendencias(Guid id)
    {
        var pendencias = await publicacaoValidator.ValidarAsync(id);
        return Ok(pendencias);
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.CampanhasVer)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var campanha = await campanhaService.ObterPorIdAsync(id) ?? throw CampanhaNaoEncontrada();
        return Ok(campanha);
    }

    [HttpPut("{id:guid}")]
    [RequerPermissao(Permissoes.CampanhasEditar)]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarCampanhaRequest request)
    {
        var campanha = await campanhaService.AtualizarAsync(id, request) ?? throw CampanhaNaoEncontrada();
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaEditada, "Campanha", id, UsuarioLogadoId());
        return Ok(campanha);
    }

    // B36: lista vouchers da campanha. Administrador vê todos; Gestor só suas campanhas.
    [HttpGet("{id:guid}/vouchers")]
    [RequerPermissao(Permissoes.CampanhasVer, Permissoes.VouchersVer)]
    public async Task<IActionResult> ListarVouchers(
        Guid id,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        Guid.TryParse(sub, out var gestorId);
        var isAdmin = User.IsInRole(nameof(PerfilUsuario.Administrador));
        return Ok(await vouchersService.ListarVouchersDaCampanhaAsync(
            id, gestorId == Guid.Empty ? null : gestorId, isAdmin, status, page, pageSize, ct));
    }

    [HttpDelete("{id:guid}")]
    [RequerPermissao(Permissoes.CampanhasExcluir)]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluido = await campanhaService.ExcluirAsync(id);
        if (!excluido) throw CampanhaNaoEncontrada();
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaExcluida, "Campanha", id, UsuarioLogadoId());
        return NoContent();
    }

    [HttpPost("{id:guid}/inativar")]
    [RequerPermissao(Permissoes.CampanhasEditar)]
    public async Task<IActionResult> Inativar(Guid id)
    {
        var campanha = await campanhaService.InativarAsync(id) ?? throw CampanhaNaoEncontrada();
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaInativada, "Campanha", id, UsuarioLogadoId(), campanha.Nome);
        return Ok(campanha);
    }

    [HttpPost("{id:guid}/reativar")]
    [RequerPermissao(Permissoes.CampanhasEditar)]
    public async Task<IActionResult> Reativar(Guid id)
    {
        var campanha = await campanhaService.ReativarAsync(id) ?? throw CampanhaNaoEncontrada();
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaAtivada, "Campanha", id, UsuarioLogadoId(), campanha.Nome);
        return Ok(campanha);
    }

    [HttpPost("{id:guid}/reenviar")]
    [RequerPermissao(Permissoes.CampanhasEnviarAprovacao)]
    public async Task<IActionResult> Reenviar(Guid id)
    {
        var solicitante = UsuarioLogadoId()
            ?? throw new NaoAutenticadoException("TOKEN_INVALIDO", "Token sem identificação do usuário.");
        var campanha = await campanhaService.ReenviarAsync(id, solicitante) ?? throw CampanhaNaoEncontrada();
        await logOperacao.RegistrarAsync(OperacaoLog.CampanhaReenviada, "Campanha", id, solicitante, campanha.Nome);
        return Ok(campanha);
    }

    [HttpGet("{id:guid}/desempenho")]
    [RequerPermissao(Permissoes.CampanhasVer)]
    public async Task<IActionResult> Desempenho(Guid id, CancellationToken ct)
        => Ok(await desempenhoService.ObterDesempenhoAsync(id, ct));

    // Agregado de vouchers (por status, taxa de utilização, desconto concedido) e ranking de campanhas.
    [HttpGet("desempenho-resumo")]
    [RequerPermissao(Permissoes.CampanhasVer)]
    public async Task<IActionResult> DesempenhoResumo(
        [FromQuery] DateTime? de = null, [FromQuery] DateTime? ate = null, CancellationToken ct = default)
        => Ok(await desempenhoService.ObterResumoAsync(de, ate, ct));

    private Guid? UsuarioLogadoId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    private static NaoEncontradoException CampanhaNaoEncontrada() =>
        new("CAMPANHA_NAO_ENCONTRADA", "Campanha nao encontrada.");
}
