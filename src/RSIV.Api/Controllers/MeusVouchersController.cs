using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Application.Vouchers;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;

namespace RSIV.Api.Controllers;

// Portal do cliente: o cliente é SEMPRE o vinculado ao usuário autenticado (claim cliente_id, recarregada do banco
// a cada requisição). Nenhuma rota aceita um identificador de cliente vindo do chamador, o que elimina IDOR.
[ApiController]
[Route("api/v1/meus-vouchers")]
[RequerPermissao(Permissoes.MeusVouchersVer)]
[EnableRateLimiting(SegurancaExtensions.PoliticaGeral)]
public class MeusVouchersController(IVoucherConsultaService consulta) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
        => Ok(await consulta.ListarPorClienteAsync(ClienteLogadoId(), status, page, pageSize, ct));

    [HttpGet("{codigo}")]
    public async Task<IActionResult> ObterPorCodigo(string codigo, CancellationToken ct)
    {
        var clienteId = ClienteLogadoId();
        var voucher = await consulta.ObterPorCodigoAsync(codigo, ct);

        // Voucher de outro cliente é indistinguível de voucher inexistente.
        if (voucher.ClienteId != clienteId)
            throw new NaoEncontradoException("VOUCHER_NAO_ENCONTRADO", "Voucher não encontrado.");

        return Ok(voucher);
    }

    private Guid ClienteLogadoId() =>
        Guid.TryParse(User.FindFirst(Permissoes.ClienteIdClaim)?.Value, out var id)
            ? id
            : throw new AcessoNegadoException("SEM_CLIENTE_VINCULADO", "Seu usuário não está vinculado a um cliente.");
}
