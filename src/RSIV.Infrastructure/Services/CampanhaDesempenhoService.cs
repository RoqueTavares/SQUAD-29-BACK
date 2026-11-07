using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CampanhaDesempenhoService(AppDbContext db) : ICampanhaDesempenhoService
{
    public async Task<DesempenhoCampanhaResponse> ObterDesempenhoAsync(Guid campanhaId, CancellationToken ct = default)
    {
        if (!await db.Campanhas.AnyAsync(c => c.Id == campanhaId, ct))
            throw new NaoEncontradoException("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada.");

        var agora = DateTime.UtcNow;

        var vouchers = await db.Vouchers
            .AsNoTracking()
            .Where(v => v.CampanhaId == campanhaId)
            .Select(v => new { v.Status, v.DataValidade, v.ClienteId })
            .ToListAsync(ct);

        var gerados = vouchers.Count;
        var utilizados = vouchers.Count(v => v.Status == StatusVoucher.Utilizado);
        var expirados = vouchers.Count(v =>
            v.Status == StatusVoucher.Expirado ||
            (v.Status == StatusVoucher.Disponivel && v.DataValidade != null && v.DataValidade < agora));
        var clientesContemplados = vouchers.Select(v => v.ClienteId).Distinct().Count();
        var taxaUtilizacao = gerados > 0 ? (decimal)utilizados / gerados : 0m;

        return new DesempenhoCampanhaResponse(gerados, utilizados, expirados, clientesContemplados, taxaUtilizacao);
    }
}
