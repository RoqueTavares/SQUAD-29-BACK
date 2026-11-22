using Microsoft.EntityFrameworkCore;
using RSIV.Application.Vouchers;
using RSIV.Domain.Campanhas;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class VoucherStatusService(AppDbContext db) : IVoucherStatusService
{
    public string CalcularStatus(string statusGravado, DateTime? dataValidade)
        => StatusVoucher.Derivar(statusGravado, dataValidade, DateTime.UtcNow);

    public async Task<int> ExpirarVencidosAsync(CancellationToken ct = default)
    {
        var agora = DateTime.UtcNow;

        // Vouchers Disponíveis com validade vencida que ainda não têm transição para Expirado no histórico
        var voucherIds = await db.Vouchers
            .AsNoTracking()
            .Where(v => v.Status == StatusVoucher.Disponivel
                     && v.DataValidade != null
                     && v.DataValidade < agora
                     && !db.VouchersHistorico.Any(h => h.VoucherId == v.Id && h.StatusNovo == StatusVoucher.Expirado))
            .Select(v => new { v.Id, v.TenantId })
            .ToListAsync(ct);

        if (voucherIds.Count == 0) return 0;

        var expirados = 0;
        foreach (var (id, tenantId) in voucherIds.Select(v => (v.Id, v.TenantId)))
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var afetadas = await db.Vouchers
                .Where(v => v.Id == id && v.Status == StatusVoucher.Disponivel)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(v => v.Status, StatusVoucher.Expirado)
                    .SetProperty(v => v.UpdatedAt, agora), ct);

            if (afetadas == 0)
            {
                await tx.RollbackAsync(ct);
                continue;
            }

            db.VouchersHistorico.Add(new VoucherHistorico
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                VoucherId = id,
                UsuarioId = null,
                StatusAnterior = StatusVoucher.Disponivel,
                StatusNovo = StatusVoucher.Expirado,
                DataAlteracao = agora,
                Observacao = "Expirado automaticamente pelo sistema."
            });
            db.LogsOperacao.Add(new RSIV.Domain.Comum.LogOperacao
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Operacao = RSIV.Domain.Comum.OperacaoLog.VoucherExpirado,
                Entidade = "Voucher",
                EntidadeId = id,
                UsuarioId = null,
                DataOperacao = agora,
                Detalhes = "Expirado automaticamente pelo sistema."
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            expirados++;
        }

        return expirados;
    }
}
