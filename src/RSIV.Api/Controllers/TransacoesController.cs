using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Application.Vendas;
using RSIV.Application.Vendas.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/transacoes")]
[Authorize(Roles = "Administrador,Gestor," + Perfis.Aplicacao)]
[EnableRateLimiting(SegurancaExtensions.PoliticaCompra)]
public class TransacoesController(ITransacaoService transacaoService) : ControllerBase
{
    // B26: registra a compra uma única vez por venda_id. Com "codigoVoucher", valida,
    // resgata e aplica o desconto (B29). 201 na criação; reenvio devolve 200 com a
    // transação já gravada.
    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] RegistrarTransacaoRequest request, CancellationToken ct)
    {
        var resultado = await transacaoService.RegistrarAsync(request, UsuarioLogadoId(), ct);

        return resultado.Criada
            ? CreatedAtAction(nameof(ObterPorId), new { id = resultado.Transacao.Id }, resultado.Transacao)
            : Ok(resultado.Transacao);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id, CancellationToken ct)
        => Ok(await transacaoService.ObterPorIdAsync(id, ct));

    private Guid? UsuarioLogadoId()
    {
        // A chave de API não é um usuário: não há usuario_id para gravar no histórico.
        if (User.IsInRole(Perfis.Aplicacao))
            return null;

        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}
