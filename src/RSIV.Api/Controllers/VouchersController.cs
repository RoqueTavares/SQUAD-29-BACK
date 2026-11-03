using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Vouchers;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Administrador,Gestor")]
public class VouchersController(IVoucherConsultaService consulta) : ControllerBase
{
    // Vouchers do cliente, com filtro por status (Disponível, Utilizado, Expirado, Cancelado) e paginação.
    [HttpGet("clientes/{clienteId:guid}/vouchers")]
    public async Task<IActionResult> ListarPorCliente(
        Guid clienteId,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await consulta.ListarPorClienteAsync(clienteId, status, page, pageSize, ct));

    // Detalhe do voucher: campanha de origem, validade e restrições.
    [HttpGet("vouchers/{codigo}")]
    public async Task<IActionResult> ObterPorCodigo(string codigo, CancellationToken ct)
        => Ok(await consulta.ObterPorCodigoAsync(codigo, ct));
}
