using RSIV.Application.Vendas.DTOs;

namespace RSIV.Application.Vendas;

public interface ITransacaoService
{
    // B26: registra a compra uma única vez por venda_id. Se a venda já existir, devolve a
    // transação gravada sem duplicar. Com voucher, valida (B27), resgata (B28) e aplica o
    // desconto; voucher rejeitado não impede a compra.
    Task<ResultadoRegistroTransacao> RegistrarAsync(
        RegistrarTransacaoRequest request, Guid? usuarioId, CancellationToken ct = default);

    Task<TransacaoResponse> ObterPorIdAsync(Guid id, CancellationToken ct = default);
}
