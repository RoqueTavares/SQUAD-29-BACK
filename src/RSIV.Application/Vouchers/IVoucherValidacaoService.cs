using RSIV.Application.Vouchers.DTOs;

namespace RSIV.Application.Vouchers;

// B27: pré-checagem de voucher, sem resgatar nem alterar o status.
public interface IVoucherValidacaoService
{
    Task<ValidarVoucherResponse> ValidarAsync(ValidarVoucherRequest request, CancellationToken ct = default);
}
