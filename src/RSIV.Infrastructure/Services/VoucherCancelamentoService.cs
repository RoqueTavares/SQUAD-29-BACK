using Microsoft.EntityFrameworkCore;
using RSIV.Application.Vouchers;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// Cancela um voucher Disponível, gravando a transição em Voucher_Historico.
// Voucher cancelado não pode ser aplicado (B27 recusa StatusVoucher.Cancelado)
// e não será expirado pelo worker (que só processa Disponível).
public class VoucherCancelamentoService(AppDbContext db) : IVoucherCancelamentoService
{
    public async Task CancelarAsync(string codigo, Guid? usuarioId, CancellationToken ct = default)
    {
        var codigoNormalizado = codigo.Trim();

        var voucher = await db.Vouchers
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Codigo == codigoNormalizado, ct)
            ?? throw new NaoEncontradoException("VOUCHER_NAO_ENCONTRADO", "Voucher não encontrado.");

        if (voucher.Status != StatusVoucher.Disponivel)
            throw new ConflitoException("VOUCHER_NAO_CANCELAVEL",
                "Apenas vouchers Disponíveis podem ser cancelados.");

        var agora = DateTime.UtcNow;

        var abrirTransacaoPropria = db.Database.IsRelational() && db.Database.CurrentTransaction is null;
        await using var transacao = abrirTransacaoPropria
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        var afetadas = await MarcarComoCanceladoAsync(voucher.Id, agora, ct);
        if (afetadas == 0)
            throw new ConflitoException("VOUCHER_NAO_CANCELAVEL",
                "O voucher não está mais disponível para cancelamento.");

        db.VouchersHistorico.Add(new VoucherHistorico
        {
            Id = Guid.NewGuid(),
            VoucherId = voucher.Id,
            UsuarioId = usuarioId,
            StatusAnterior = StatusVoucher.Disponivel,
            StatusNovo = StatusVoucher.Cancelado,
            DataAlteracao = agora,
            Observacao = "Cancelado."
        });
        await db.SaveChangesAsync(ct);

        if (transacao is not null)
            await transacao.CommitAsync(ct);
    }

    private async Task<int> MarcarComoCanceladoAsync(Guid voucherId, DateTime agora, CancellationToken ct)
    {
        if (db.Database.IsRelational())
        {
            return await db.Vouchers
                .Where(v => v.Id == voucherId && v.Status == StatusVoucher.Disponivel)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(v => v.Status, StatusVoucher.Cancelado)
                    .SetProperty(v => v.UpdatedAt, agora), ct);
        }

        // Provedores não relacionais (InMemory, testes): verificação sequencial sem concorrência.
        var voucher = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == voucherId, ct);
        if (voucher is not { Status: StatusVoucher.Disponivel })
            return 0;

        voucher.Status = StatusVoucher.Cancelado;
        voucher.UpdatedAt = agora;
        return 1;
    }
}
