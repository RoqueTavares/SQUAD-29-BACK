using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Solicitacoes;
using RSIV.Application.Solicitacoes.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class SolicitacaoConsultaService(AppDbContext db) : ISolicitacaoConsultaService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<PagedResult<SolicitacaoListaItemResponse>> ListarAsync(
        int page,
        int pageSize,
        string? status,
        bool gestorVeTodas,
        Guid usuarioId)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);
        var statusFiltro = string.IsNullOrWhiteSpace(status) ? StatusCampanha.AguardandoAnalise : status.Trim();

        var query = db.SolicitacoesPublicacao
            .AsNoTracking()
            .Include(s => s.Solicitante)
            .Include(s => s.Campanha)
            .Where(s => s.Status == statusFiltro);

        if (!gestorVeTodas)
            query = query.Where(s => s.SolicitanteId == usuarioId);

        var total = await query.CountAsync();
        var itens = await query
            .OrderByDescending(s => s.DataSolicitacao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<SolicitacaoListaItemResponse>(
            itens.Select(ParaLista).ToList(),
            total,
            page,
            pageSize);
    }

    public async Task<SolicitacaoDetalheResponse> ObterPorIdAsync(Guid id, bool gestorVeTodas, Guid usuarioId)
    {
        var solicitacao = await db.SolicitacoesPublicacao
            .AsNoTracking()
            .Include(s => s.Solicitante)
            .Include(s => s.Campanha).ThenInclude(c => c.TipoBeneficio)
            .Include(s => s.Campanha).ThenInclude(c => c.Regras).ThenInclude(r => r.TipoRegra)
            .Include(s => s.Campanha).ThenInclude(c => c.Restricao)
            .FirstOrDefaultAsync(s => s.Id == id && (gestorVeTodas || s.SolicitanteId == usuarioId));

        if (solicitacao is null)
            throw new NaoEncontradoException("SOLICITACAO_NAO_ENCONTRADA", "Solicitação não encontrada.");

        return ParaDetalhe(solicitacao);
    }

    private static SolicitacaoListaItemResponse ParaLista(SolicitacaoPublicacao solicitacao) =>
        new(
            solicitacao.Id,
            solicitacao.CampanhaId,
            solicitacao.Status,
            solicitacao.Campanha.Nome,
            solicitacao.Campanha.Descricao,
            solicitacao.DataSolicitacao,
            new AdministradorResponse(solicitacao.Solicitante.Id, solicitacao.Solicitante.Nome, solicitacao.Solicitante.Email));

    private static SolicitacaoDetalheResponse ParaDetalhe(SolicitacaoPublicacao solicitacao)
    {
        var campanha = solicitacao.Campanha;
        var restricao = campanha.Restricao;

        return new SolicitacaoDetalheResponse(
            solicitacao.Id,
            solicitacao.Status,
            campanha.Nome,
            campanha.Descricao,
            new PeriodoResponse(campanha.DataInicio, campanha.DataFim),
            new BeneficioResponse(campanha.TipoBeneficio.Id, campanha.TipoBeneficio.Nome),
            campanha.Regras
                .OrderBy(r => r.TipoRegra.Nome)
                .Select(r => new RegraResponse(r.Id, r.TipoRegra.Nome, r.Descricao, r.Valor, r.Quantidade))
                .ToList(),
            restricao is null
                ? null
                : new RestricoesResponse(
                    restricao.ValorMinimo,
                    restricao.LimiteUsoCliente,
                    restricao.DataInicioValidade,
                    restricao.DataFimValidade),
            restricao is null
                ? null
                : new LimitesResponse(restricao.ValorMinimo, restricao.LimiteUsoCliente),
            new AdministradorResponse(solicitacao.Solicitante.Id, solicitacao.Solicitante.Nome, solicitacao.Solicitante.Email));
    }
}
