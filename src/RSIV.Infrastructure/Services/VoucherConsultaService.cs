using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Vouchers;
using RSIV.Application.Vouchers.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B31 — consultas de voucher. "Expirado" é calculado na leitura: voucher Disponível cuja
// validade já passou aparece como Expirado, sem depender de job que atualize a linha.
public class VoucherConsultaService(AppDbContext db) : IVoucherConsultaService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<PagedResult<VoucherResumoResponse>> ListarPorClienteAsync(
        Guid clienteId, string? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);
        var agora = DateTime.UtcNow;

        string? statusFiltro = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!StatusVoucher.TryNormalizar(status, out var normalizado))
                throw new ValidacaoException("STATUS_INVALIDO",
                    $"Status inválido. Use {string.Join(", ", StatusVoucher.Todos)}.", "status");
            statusFiltro = normalizado;
        }

        if (!await db.Clientes.AnyAsync(c => c.Id == clienteId, ct))
            throw new NaoEncontradoException("CLIENTE_NAO_ENCONTRADO", "Cliente não encontrado.");

        var query = db.Vouchers.AsNoTracking().Where(v => v.ClienteId == clienteId);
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
                v.Id, v.Codigo, v.Status, v.CampanhaId, CampanhaNome = v.Campanha.Nome,
                v.DataGeracao, v.DataValidade, v.DataUtilizacao
            })
            .ToListAsync(ct);

        var itens = vouchers
            .Select(v => new VoucherResumoResponse(
                v.Id, v.Codigo,
                StatusVoucher.Derivar(v.Status, v.DataValidade, agora),
                v.CampanhaId, v.CampanhaNome, v.DataGeracao, v.DataValidade, v.DataUtilizacao))
            .ToList();

        return new PagedResult<VoucherResumoResponse>(itens, total, page, pageSize);
    }

    public async Task<VoucherDetalheResponse> ObterPorCodigoAsync(string codigo, CancellationToken ct = default)
    {
        var codigoNormalizado = codigo.Trim();
        var voucher = await db.Vouchers
            .AsNoTracking()
            .Include(v => v.Campanha).ThenInclude(c => c.TipoBeneficio)
            .Include(v => v.Campanha).ThenInclude(c => c.Restricao)
            .Include(v => v.Campanha).ThenInclude(c => c.Canais)
            .FirstOrDefaultAsync(v => v.Codigo == codigoNormalizado, ct)
            ?? throw new NaoEncontradoException("VOUCHER_NAO_ENCONTRADO", "Voucher não encontrado.");

        var campanha = voucher.Campanha;
        var restricao = campanha.Restricao;

        return new VoucherDetalheResponse(
            voucher.Id,
            voucher.Codigo,
            StatusVoucher.Derivar(voucher.Status, voucher.DataValidade, DateTime.UtcNow),
            voucher.ClienteId,
            voucher.DataGeracao,
            voucher.DataValidade,
            voucher.DataUtilizacao,
            new CampanhaOrigemResponse(
                campanha.Id,
                campanha.Nome,
                campanha.Descricao,
                campanha.DataInicio,
                campanha.DataFim,
                campanha.TipoBeneficio.Nome,
                campanha.TipoBeneficio.UnidadeValor,
                campanha.ValorBeneficio),
            restricao is null
                ? null
                : new RestricoesVoucherResponse(
                    restricao.ValorMinimo,
                    restricao.LimiteUsoCliente,
                    restricao.DataInicioValidade,
                    restricao.DataFimValidade,
                    campanha.Canais.Select(c => c.CanalId).ToList()));
    }

    public async Task<IReadOnlyList<VoucherHistoricoResponse>> ObterHistoricoAsync(string codigo, CancellationToken ct = default)
    {
        var codigoNormalizado = codigo.Trim();
        var voucherId = await db.Vouchers
            .AsNoTracking()
            .Where(v => v.Codigo == codigoNormalizado)
            .Select(v => (Guid?)v.Id)
            .FirstOrDefaultAsync(ct)
            ?? throw new NaoEncontradoException("VOUCHER_NAO_ENCONTRADO", "Voucher não encontrado.");

        return await db.VouchersHistorico
            .AsNoTracking()
            .Where(h => h.VoucherId == voucherId)
            .OrderBy(h => h.DataAlteracao)
            .Select(h => new VoucherHistoricoResponse(
                h.Id,
                h.StatusAnterior,
                h.StatusNovo,
                h.DataAlteracao,
                h.UsuarioId,
                h.Usuario != null ? h.Usuario.Nome : null,
                h.Observacao))
            .ToListAsync(ct);
    }

    // Mesma regra de StatusVoucher.Derivar, traduzida para SQL pelo EF.
    private static Expression<Func<Voucher, bool>> PredicadoStatus(string status, DateTime agora) => status switch
    {
        StatusVoucher.Disponivel => v => v.Status == StatusVoucher.Disponivel
                                         && (v.DataValidade == null || v.DataValidade >= agora),
        StatusVoucher.Expirado => v => v.Status == StatusVoucher.Expirado
                                       || (v.Status == StatusVoucher.Disponivel && v.DataValidade != null && v.DataValidade < agora),
        _ => v => v.Status == status
    };
}
