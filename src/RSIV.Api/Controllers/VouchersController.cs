using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Vouchers;
using RSIV.Application.Vouchers.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class VouchersController(
    IVoucherConsultaService consulta,
    IVoucherValidacaoService validacao,
    IVoucherCancelamentoService cancelamento) : ControllerBase
{
    // Vouchers do cliente, com filtro por status (Disponível, Utilizado, Expirado, Cancelado) e paginação.
    [HttpGet("clientes/{clienteId:guid}/vouchers")]
    [Authorize(Roles = "Administrador,Gestor")]
    public async Task<IActionResult> ListarPorCliente(
        Guid clienteId,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await consulta.ListarPorClienteAsync(clienteId, status, page, pageSize, ct));

    // Detalhe do voucher: campanha de origem, validade e restrições.
    [HttpGet("vouchers/{codigo}")]
    [Authorize(Roles = "Administrador,Gestor")]
    public async Task<IActionResult> ObterPorCodigo(string codigo, CancellationToken ct)
        => Ok(await consulta.ObterPorCodigoAsync(codigo, ct));

    // B27: pré-checagem da aplicação do voucher, sem resgatar nem alterar o status.
    // A chave de API do sistema de vendas pode chamar esta rota (B25).
    [HttpPost("vouchers/validar")]
    [Authorize(Roles = "Administrador,Gestor," + Perfis.Aplicacao)]
    public async Task<IActionResult> Validar(
        [FromBody] ValidarVoucherRequest request, CancellationToken ct)
        => Ok(await validacao.ValidarAsync(request, ct));

    // Cancela o voucher (apenas Disponível → Cancelado). Voucher cancelado não é aplicado
    // e não será expirado pelo worker de expiração automática.
    [HttpPatch("vouchers/{codigo}/status")]
    [Authorize(Roles = "Administrador,Gestor")]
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

        await cancelamento.CancelarAsync(codigo, usuarioId == Guid.Empty ? null : usuarioId, ct);
        return NoContent();
    }
}
