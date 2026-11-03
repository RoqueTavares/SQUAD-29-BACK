using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Vendas;

namespace RSIV.Application.Vendas;

public record ResultadoValidacaoVoucher(
    bool Aprovado,
    Voucher? Voucher,
    IReadOnlyList<MotivoRejeicao> Motivos);

// B27: decide se um voucher pode ser usado numa compra. Só lê; é usado pela
// pré-checagem (B27) e pelo registro da compra (B29).
public interface IVoucherValidador
{
    Task<ResultadoValidacaoVoucher> ValidarAsync(
        string codigo,
        Guid clienteId,
        Guid lojaId,
        Canal canal,
        ContextoTransacao contexto,
        DateTime agora,
        CancellationToken ct = default);
}
