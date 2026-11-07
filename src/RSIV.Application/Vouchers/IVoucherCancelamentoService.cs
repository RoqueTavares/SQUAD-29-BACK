namespace RSIV.Application.Vouchers;

public interface IVoucherCancelamentoService
{
    Task CancelarAsync(string codigo, Guid? usuarioId, CancellationToken ct = default);
}
