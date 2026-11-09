using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Vouchers.DTOs;

namespace RSIV.Application.Vouchers;

// B31: consultas de voucher. O status "Expirado" é calculado na leitura.
public interface IVoucherConsultaService
{
    Task<PagedResult<VoucherResumoResponse>> ListarPorClienteAsync(
        Guid clienteId, string? status, int page, int pageSize, CancellationToken ct = default);

    Task<VoucherDetalheResponse> ObterPorCodigoAsync(string codigo, CancellationToken ct = default);

    // Histórico de mudanças de status do voucher (tabela Voucher_Historico), em ordem cronológica.
    Task<IReadOnlyList<VoucherHistoricoResponse>> ObterHistoricoAsync(string codigo, CancellationToken ct = default);
}
