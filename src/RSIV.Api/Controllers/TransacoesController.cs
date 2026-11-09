using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.Vendas;
using RSIV.Application.Vendas.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/transacoes")]
[Authorize]
[EnableRateLimiting(SegurancaExtensions.PoliticaCompra)]
public class TransacoesController(ITransacaoService transacaoService) : ControllerBase
{
    // B26: registra a compra uma unica vez por venda_id. Com "codigoVoucher", valida,
    // resgata e aplica o desconto (B29). 201 na criacao; reenvio devolve 200 com a
    // transacao ja gravada.
    [HttpPost]
    [RequerPermissao(Permissoes.VendasRegistrar)]
    public async Task<IActionResult> Registrar([FromBody] RegistrarTransacaoRequest request, CancellationToken ct)
    {
        var resultado = await transacaoService.RegistrarAsync(request, UsuarioLogadoId(), ct);

        return resultado.Criada
            ? CreatedAtAction(nameof(ObterPorId), new { id = resultado.Transacao.Id }, resultado.Transacao)
            : Ok(resultado.Transacao);
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.VendasRegistrar)]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken ct)
        => Ok(await transacaoService.ObterPorIdAsync(id, ct));

    private Guid? UsuarioLogadoId()
    {
        // A chave de API nao e um usuario: nao ha usuario_id para gravar no historico.
        if (User.IsInRole(Perfis.Aplicacao))
            return null;

        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}
