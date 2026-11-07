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
            .Select(v => v.Id)
            .ToListAsync(ct);

        if (voucherIds.Count == 0) return 0;

        var expirados = 0;
        foreach (var id in voucherIds)
        {
            var afetadas = await db.Vouchers
                .Where(v => v.Id == id && v.Status == StatusVoucher.Disponivel)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(v => v.Status, StatusVoucher.Expirado)
                    .SetProperty(v => v.UpdatedAt, agora), ct);

            if (afetadas == 0) continue;

            db.VouchersHistorico.Add(new VoucherHistorico
            {
                Id = Guid.NewGuid(),
                VoucherId = id,
                UsuarioId = null,
                StatusAnterior = StatusVoucher.Disponivel,
                StatusNovo = StatusVoucher.Expirado,
                DataAlteracao = agora,
                Observacao = "Expirado automaticamente pelo sistema."
            });
            expirados++;
        }

        if (expirados > 0)
            await db.SaveChangesAsync(ct);

        return expirados;
    }
}
