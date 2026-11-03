namespace RSIV.Application.Vendas;

// B30: gera os vouchers das campanhas elegíveis para uma compra já gravada.
// Idempotente: reprocessar a mesma compra não cria vouchers repetidos.
public interface IGeradorVouchers
{
    // Devolve quantos vouchers novos foram criados.
    Task<int> GerarAsync(Guid transacaoId, CancellationToken ct = default);
}

// Processa os jobs de geração de vouchers pendentes (com nova tentativa e registro de falha).
public interface IProcessadorJobsVoucher
{
    // Devolve quantos jobs foram concluídos nesta rodada.
    Task<int> ProcessarPendentesAsync(CancellationToken ct = default);
}
