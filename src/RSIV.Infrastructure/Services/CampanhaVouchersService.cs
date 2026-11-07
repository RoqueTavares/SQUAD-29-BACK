using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Vouchers.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B36 — lista vouchers de uma campanha com controle de acesso por perfil.
// Administrador vê todos; Gestor só vê vouchers de campanhas que ele gerencia.
public class CampanhaVouchersService(AppDbContext db) : ICampanhaVouchersService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<PagedResult<VoucherCampanhaResponse>> ListarVouchersDaCampanhaAsync(
        Guid campanhaId,
        Guid? gestorId,
        bool isAdministrador,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);
        var agora = DateTime.UtcNow;

        var campanha = await db.Campanhas
            .AsNoTracking()
            .Select(c => new { c.Id, c.GestorId })
            .FirstOrDefaultAsync(c => c.Id == campanhaId, ct)
            ?? throw new NaoEncontradoException("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada.");

        if (!isAdministrador && campanha.GestorId != gestorId)
            throw new AcessoNegadoException("ACESSO_NEGADO", "Você não tem permissão para visualizar os vouchers desta campanha.");

        string? statusFiltro = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!StatusVoucher.TryNormalizar(status, out var normalizado))
                throw new ValidacaoException("STATUS_INVALIDO",
                    $"Status inválido. Use {string.Join(", ", StatusVoucher.Todos)}.", "status");
            statusFiltro = normalizado;
        }

        var query = db.Vouchers
            .AsNoTracking()
            .Where(v => v.CampanhaId == campanhaId);

        if (statusFiltro is not null)
            query = query.Where(PredicadoStatus(statusFiltro, agora));

        var total = await query.CountAsync(ct);

        var vouchers = await query
            .OrderByDescending(v => v.DataGeracao)
            .ThenBy(v => v.Codigo)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new
            {
                v.Id,
                v.Codigo,
                v.Status,
                v.ClienteId,
                v.CampanhaId,
                CampanhaNome = v.Campanha.Nome,
                v.DataGeracao,
                v.DataValidade,
                v.DataUtilizacao
            })
            .ToListAsync(ct);

        var itens = vouchers
            .Select(v => new VoucherCampanhaResponse(
                v.Id,
                v.Codigo,
                StatusVoucher.Derivar(v.Status, v.DataValidade, agora),
                v.ClienteId,
                v.CampanhaId,
                v.CampanhaNome,
                v.DataGeracao,
                v.DataValidade,
                v.DataUtilizacao))
            .ToList();

        return new PagedResult<VoucherCampanhaResponse>(itens, total, page, pageSize);
    }

    // Mesma regra de StatusVoucher.Derivar traduzida para SQL pelo EF.
    private static Expression<Func<Voucher, bool>> PredicadoStatus(string status, DateTime agora) => status switch
    {
        StatusVoucher.Disponivel => v => v.Status == StatusVoucher.Disponivel
                                         && (v.DataValidade == null || v.DataValidade >= agora),
        StatusVoucher.Expirado => v => v.Status == StatusVoucher.Expirado
                                       || (v.Status == StatusVoucher.Disponivel && v.DataValidade != null && v.DataValidade < agora),
        _ => v => v.Status == status
    };
}
