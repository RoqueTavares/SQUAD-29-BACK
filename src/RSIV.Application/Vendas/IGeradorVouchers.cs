namespace RSIV.Application.Vendas;

// B30: gera os vouchers das campanhas elegíveis para uma compra já gravada.
// Idempotente: reprocessar a mesma compra não cria vouchers repetidos.
public interface IGeradorVouchers
{
    // Devolve quantos vouchers novos foram criados.
    Task<int> GerarAsync(Guid transacaoId, CancellationToken ct = default);
}

// Fila em memória que desacopla a resposta da compra da geração dos vouchers.
public interface IFilaGeracaoVoucher
{
    ValueTask EnfileirarAsync(Guid transacaoId, CancellationToken ct = default);
}
