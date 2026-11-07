using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Vouchers.DTOs;

namespace RSIV.Application.Campanhas;

// B36: lista vouchers de uma campanha. Administrador vê tudo; Gestor só suas campanhas.
public interface ICampanhaVouchersService
{
    Task<PagedResult<VoucherCampanhaResponse>> ListarVouchersDaCampanhaAsync(
        Guid campanhaId,
        Guid? gestorId,
        bool isAdministrador,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default);
}
