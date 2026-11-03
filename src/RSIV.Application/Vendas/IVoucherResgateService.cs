namespace RSIV.Application.Vendas;

// B28: consome o voucher de forma atômica (só muda se ainda estiver Disponível).
public interface IVoucherResgateService
{
    // Lança ConflitoException (409) se o voucher já não está Disponível.
    Task ResgatarAsync(Guid voucherId, Guid? transacaoId, Guid? usuarioId, CancellationToken ct = default);

    // Mesma operação, sem exceção: false quando outra requisição resgatou primeiro.
    Task<bool> TentarResgatarAsync(Guid voucherId, Guid? transacaoId, Guid? usuarioId, CancellationToken ct = default);
}
