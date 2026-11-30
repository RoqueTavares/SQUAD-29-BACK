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

        // Agregação no banco: não traz uma linha por voucher para a memória (campanhas grandes têm centenas de milhares).
        // As consultas são sequenciais porque o DbContext não suporta operações concorrentes.
        var vouchers = db.Vouchers.AsNoTracking().Where(v => v.CampanhaId == campanhaId);

        var gerados = await vouchers.CountAsync(ct);
        var utilizados = await vouchers.CountAsync(v => v.Status == StatusVoucher.Utilizado, ct);
        var expirados = await vouchers.CountAsync(v =>
            v.Status == StatusVoucher.Expirado ||
            (v.Status == StatusVoucher.Disponivel && v.DataValidade != null && v.DataValidade < agora), ct);
        var clientesContemplados = await vouchers.Select(v => v.ClienteId).Distinct().CountAsync(ct);
        var taxaUtilizacao = gerados > 0 ? (decimal)utilizados / gerados : 0m;

        return new DesempenhoCampanhaResponse(gerados, utilizados, expirados, clientesContemplados, taxaUtilizacao);
    }

    private const int TamanhoTop = 5;

    public async Task<DesempenhoResumoResponse> ObterResumoAsync(DateTime? de, DateTime? ate, CancellationToken ct = default)
    {
        var inicio = de is null ? (DateTime?)null : DateTime.SpecifyKind(de.Value.Date, DateTimeKind.Utc);
        // "ate" é inclusivo no dia informado.
        var fimExclusivo = ate is null ? (DateTime?)null : DateTime.SpecifyKind(ate.Value.Date.AddDays(1), DateTimeKind.Utc);
        if (inicio is not null && fimExclusivo is not null && fimExclusivo <= inicio)
            throw new ValidacaoException("PERIODO_INVALIDO", "A data final não pode ser anterior à data inicial.", "ate");

        var agora = DateTime.UtcNow;

        var vouchers = db.Vouchers.AsNoTracking().AsQueryable();
        var compras = db.TransacoesCompra.AsNoTracking().Where(t => t.VoucherId != null);
        if (inicio is { } i)
        {
            vouchers = vouchers.Where(v => v.DataGeracao >= i);
            compras = compras.Where(t => t.DataCompra >= i);
        }
        if (fimExclusivo is { } f)
        {
            vouchers = vouchers.Where(v => v.DataGeracao < f);
            compras = compras.Where(t => t.DataCompra < f);
        }

        // Agregações no banco: uma consulta por vouchers, uma por descontos e uma por campanhas (sem N+1).
        var agregados = await vouchers
            .GroupBy(v => v.CampanhaId)
            .Select(g => new
            {
                CampanhaId = g.Key,
                Gerados = g.Count(),
                Disponiveis = g.Count(v => v.Status == StatusVoucher.Disponivel && (v.DataValidade == null || v.DataValidade >= agora)),
                Utilizados = g.Count(v => v.Status == StatusVoucher.Utilizado),
                Cancelados = g.Count(v => v.Status == StatusVoucher.Cancelado),
                Expirados = g.Count(v => v.Status == StatusVoucher.Expirado
                    || (v.Status == StatusVoucher.Disponivel && v.DataValidade != null && v.DataValidade < agora)),
                Clientes = g.Select(v => v.ClienteId).Distinct().Count()
            })
            .ToListAsync(ct);

        var descontos = (await compras
                .GroupBy(t => t.Voucher!.CampanhaId)
                .Select(g => new { CampanhaId = g.Key, Total = g.Sum(t => t.ValorDesconto) })
                .ToListAsync(ct))
            .ToDictionary(x => x.CampanhaId, x => x.Total);

        var campanhas = (await db.Campanhas.AsNoTracking()
                .Select(c => new { c.Id, c.Nome, c.Status })
                .ToListAsync(ct))
            .ToDictionary(c => c.Id);

        var itens = agregados
            .Where(a => campanhas.ContainsKey(a.CampanhaId))
            .Select(a => new DesempenhoCampanhaItemResponse(
                a.CampanhaId,
                campanhas[a.CampanhaId].Nome,
                campanhas[a.CampanhaId].Status,
                a.Gerados, a.Utilizados, a.Expirados, a.Cancelados, a.Clientes,
                a.Gerados > 0 ? (decimal)a.Utilizados / a.Gerados : 0m,
                descontos.GetValueOrDefault(a.CampanhaId)))
            .OrderByDescending(x => x.Utilizados).ThenByDescending(x => x.Gerados).ThenBy(x => x.Nome)
            .ToList();

        var gerados = agregados.Sum(a => a.Gerados);
        var utilizados = agregados.Sum(a => a.Utilizados);
        var clientes = await vouchers.Select(v => v.ClienteId).Distinct().CountAsync(ct);

        return new DesempenhoResumoResponse(
            inicio,
            fimExclusivo?.AddDays(-1),
            campanhas.Count,
            gerados,
            new DesempenhoPorStatusResponse(
                agregados.Sum(a => a.Disponiveis), utilizados,
                agregados.Sum(a => a.Expirados), agregados.Sum(a => a.Cancelados)),
            clientes,
            gerados > 0 ? (decimal)utilizados / gerados : 0m,
            descontos.Values.Sum(),
            itens.Take(TamanhoTop).ToList(),
            itens);
    }
}
