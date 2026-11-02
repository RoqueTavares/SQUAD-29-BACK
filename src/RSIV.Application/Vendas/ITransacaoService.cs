using RSIV.Application.Vendas.DTOs;

namespace RSIV.Application.Vendas;

public interface ITransacaoService
{
    // Registra a compra. Se vier voucher, valida (B27), resgata (B28) e aplica o desconto;
    // voucher rejeitado não impede a compra: só fica registrado o motivo.
    Task<TransacaoResponse> RegistrarAsync(RegistrarTransacaoRequest request, Guid? usuarioId, CancellationToken ct = default);
}
