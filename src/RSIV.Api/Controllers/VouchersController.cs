using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.Logs;
using RSIV.Application.Vouchers;
using RSIV.Application.Vouchers.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1")]
[EnableRateLimiting(SegurancaExtensions.PoliticaGeral)]
public class VouchersController(
    IVoucherConsultaService consulta,
    IVoucherValidacaoService validacao,
    IVoucherCancelamentoService cancelamento,
    ILogOperacaoService logOperacao) : ControllerBase
{
    // Vouchers do cliente, com filtro por status (Disponível, Utilizado, Expirado, Cancelado) e paginação.
    [HttpGet("clientes/{clienteId:guid}/vouchers")]
    [RequerPermissao(Permissoes.VouchersVer)]
    public async Task<IActionResult> ListarPorCliente(
        Guid clienteId,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await consulta.ListarPorClienteAsync(clienteId, status, page, pageSize, ct));

    // Detalhe do voucher: campanha de origem, validade e restrições.
    [HttpGet("vouchers/{codigo}")]
    [RequerPermissao(Permissoes.VouchersVer)]
    public async Task<IActionResult> ObterPorCodigo(string codigo, CancellationToken ct)
        => Ok(await consulta.ObterPorCodigoAsync(codigo, ct));

    // Histórico de mudanças de status do voucher, com o nome de quem alterou quando houve usuário.
    [HttpGet("vouchers/{codigo}/historico")]
    [RequerPermissao(Permissoes.VouchersVer)]
    public async Task<IActionResult> Historico(string codigo, CancellationToken ct)
        => Ok(await consulta.ObterHistoricoAsync(codigo, ct));

    // B27: pré-checagem da aplicação do voucher, sem resgatar nem alterar o status.
    // A chave de API do sistema de vendas pode chamar esta rota (B25).
    [HttpPost("vouchers/validar")]
    [EnableRateLimiting(SegurancaExtensions.PoliticaCompra)]
    [RequerPermissao(Permissoes.VouchersValidar)]
    public async Task<IActionResult> Validar(
        [FromBody] ValidarVoucherRequest request, CancellationToken ct)
        => Ok(await validacao.ValidarAsync(request, ct));

    // Cancela o voucher (apenas Disponível → Cancelado). Voucher cancelado não é aplicado
    // e não será expirado pelo worker de expiração automática.
    [HttpPatch("vouchers/{codigo}/status")]
    [RequerPermissao(Permissoes.VouchersCancelar)]
    public async Task<IActionResult> AlterarStatus(
        string codigo,
        [FromBody] CancelarVoucherRequest request,
        CancellationToken ct = default)
    {
        if (!string.Equals(request.NovoStatus, StatusVoucher.Cancelado, StringComparison.OrdinalIgnoreCase))
            throw new ValidacaoException("STATUS_INVALIDO",
                "Apenas Cancelado é permitido nesta operação.", "novoStatus");

        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        Guid.TryParse(sub, out var usuarioId);

        Guid? responsavel = usuarioId == Guid.Empty ? null : usuarioId;
        await cancelamento.CancelarAsync(codigo, responsavel, ct);
        await logOperacao.RegistrarAsync(OperacaoLog.VoucherCancelado, "Voucher", null, responsavel, codigo.Trim(), ct);
        return NoContent();
    }
}
