using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CampanhaService(AppDbContext db) : ICampanhaService
{
    private const int TamanhoMaximoPagina = 100;

    private static readonly HashSet<string> StatusEditaveis =
    [
        StatusCampanha.Rascunho,
        StatusCampanha.AguardandoAnalise
    ];

    public async Task<CampanhaResponse> CriarAsync(CriarCampanhaRequest request)
    {
        ValidarValorBeneficio(request.ValorBeneficio);
        await ValidarLojasDoGrupoAsync(request.GrupoLojasId, request.LojaIds);

        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = request.Nome,
            DataInicio = request.DataInicio,
            DataFim = request.DataFim,
            Status = StatusCampanha.AguardandoAnalise,
            GrupoId = request.GrupoLojasId,
            TipoBeneficioId = request.TipoBeneficioId,
            ValorBeneficio = request.ValorBeneficio,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Campanhas.Add(campanha);

        foreach (var lojaId in request.LojaIds)
            db.CampanhasLojas.Add(new CampanhaLoja { CampanhaId = campanha.Id, LojaId = lojaId });

        foreach (var canalId in request.CanalIds)
            db.CampanhasCanais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = canalId });

        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }

    public async Task<PagedResult<CampanhaResponse>> ListarAsync(int page, int pageSize, string? status, string? situacao)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);
        var query = db.Campanhas.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(c => c.Status == status);

        if (!string.IsNullOrWhiteSpace(situacao))
        {
            if (!Enum.TryParse<SituacaoCampanha>(situacao, ignoreCase: true, out var situacaoFiltro) || !Enum.IsDefined(situacaoFiltro))
                throw new ValidacaoException("SITUACAO_INVALIDA",
                    "Situação inválida. Use Inativa, Agendada, Ativa ou Encerrada.", "situacao");

            query = query.Where(PredicadoSituacao(situacaoFiltro, DateTime.UtcNow.Date));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var responses = new List<CampanhaResponse>();
        foreach (var c in items)
            responses.Add(await ToResponseAsync(c));

        return new PagedResult<CampanhaResponse>(responses, total, page, pageSize);
    }

    public async Task<CampanhaResponse?> ObterPorIdAsync(Guid id)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        return campanha is null ? null : await ToResponseAsync(campanha);
    }

    public async Task<CampanhaResponse?> AtualizarAsync(Guid id, AtualizarCampanhaRequest request)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        if (campanha is null) return null;

        if (!StatusEditaveis.Contains(campanha.Status))
            throw new ConflitoException("CAMPANHA_NAO_EDITAVEL",
                 $"Campanha com status '{campanha.Status}' não pode ser editada.");

        var grupoIdFinal = request.GrupoLojasId ?? campanha.GrupoId;

        var lojasAtuais = await db.CampanhasLojas
            .Where(cl => cl.CampanhaId == id)
            .Select(cl => cl.LojaId)
            .ToListAsync();

        var lojaIdsFinais = request.LojaIds ?? lojasAtuais;

        await ValidarLojasDoGrupoAsync(grupoIdFinal, lojaIdsFinais);

        if (request.Nome is not null) campanha.Nome = request.Nome;
        if (request.DataInicio is not null) campanha.DataInicio = request.DataInicio.Value;
        if (request.DataFim is not null) campanha.DataFim = request.DataFim.Value;
        if (request.GrupoLojasId is not null) campanha.GrupoId = request.GrupoLojasId.Value;
        if (request.TipoBeneficioId is not null) campanha.TipoBeneficioId = request.TipoBeneficioId.Value;
        if (request.ValorBeneficio is not null)
        {
            ValidarValorBeneficio(request.ValorBeneficio);
            campanha.ValorBeneficio = request.ValorBeneficio;
        }
        campanha.GrupoId = grupoIdFinal;

        if (request.TipoBeneficioId is not null)
            campanha.TipoBeneficioId = request.TipoBeneficioId.Value;

        campanha.UpdatedAt = DateTime.UtcNow;

        if (request.LojaIds is not null || request.GrupoLojasId is not null)
        {
            var antigas = db.CampanhasLojas.Where(cl => cl.CampanhaId == id);
            db.CampanhasLojas.RemoveRange(antigas);

            foreach (var lojaId in lojaIdsFinais)
            db.CampanhasLojas.Add(new CampanhaLoja
            {
                CampanhaId = id,
                LojaId = lojaId
            });
        }

        if (request.CanalIds is not null)
        {
            var antigas = db.CampanhasCanais.Where(cc => cc.CampanhaId == id);
            db.CampanhasCanais.RemoveRange(antigas);

            foreach (var canalId in request.CanalIds)
                db.CampanhasCanais.Add(new CampanhaCanal
                {
                    CampanhaId = id,
                    CanalId = canalId
                });
        }

        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }


    public async Task<bool> ExcluirAsync(Guid id)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        if (campanha is null) return false;

        if (campanha.Status != StatusCampanha.Rascunho && campanha.Status != StatusCampanha.AguardandoAnalise)
            throw new ConflitoException("CAMPANHA_NAO_EXCLUIVEL",
                $"Campanha com status '{campanha.Status}' não pode ser excluída.");

        db.Campanhas.Remove(campanha);
        await db.SaveChangesAsync();
        return true;
    }

    private async Task<CampanhaResponse> ToResponseAsync(Campanha campanha)
    {
        var lojaIds = await db.CampanhasLojas
            .Where(cl => cl.CampanhaId == campanha.Id)
            .Select(cl => cl.LojaId)
            .ToListAsync();

        var canalIds = await db.CampanhasCanais
            .Where(cc => cc.CampanhaId == campanha.Id)
            .Select(cc => cc.CanalId)
            .ToListAsync();

        return new CampanhaResponse(
            campanha.Id,
            campanha.Nome,
            campanha.DataInicio,
            campanha.DataFim,
            campanha.Status,
            campanha.GrupoId,
            campanha.TipoBeneficioId,
            lojaIds,
            canalIds,
            campanha.DataPublicacao,
            CalcularSituacao(campanha, DateTime.UtcNow.Date),
            campanha.CreatedAt,
            campanha.UpdatedAt ?? campanha.CreatedAt,
            campanha.ValorBeneficio
        );
    }

    private static void ValidarValorBeneficio(decimal? valor)
    {
        if (valor is < 0)
            throw new ValidacaoException("VALOR_BENEFICIO_INVALIDO",
                "O valor do benefício não pode ser negativo.", "valorBeneficio");
    }

    private static SituacaoCampanha CalcularSituacao(Campanha campanha, DateTime hoje) =>
        SituacaoCampanhaRegras.Calcular(campanha, hoje);

    // Mesma regra de CalcularSituacao, traduzida para SQL pelo EF.
    private static Expression<Func<Campanha, bool>> PredicadoSituacao(SituacaoCampanha situacao, DateTime hoje) =>
        situacao switch
        {
            SituacaoCampanha.Inativa => c => c.DataPublicacao == null,
            SituacaoCampanha.Agendada => c => c.DataPublicacao != null && hoje < c.DataInicio.Date,
            SituacaoCampanha.Ativa => SituacaoCampanhaRegras.PredicadoAtiva(hoje),
            _ => c => c.DataPublicacao != null && hoje > c.DataFim.Date
        };

    private async Task ValidarLojasDoGrupoAsync(
    Guid grupoId,
    IEnumerable<Guid> lojaIds)
    {
        var grupoExiste = await db.GruposLojas
        .AnyAsync(g => g.Id == grupoId);

    if (!grupoExiste)
        throw new NaoEncontradoException(
            "GRUPO_NAO_ENCONTRADO",
            "Grupo de lojas não encontrado.");

    var ids = lojaIds.Distinct().ToList();

    var quantidadeValida = await db.Lojas
        .CountAsync(l => ids.Contains(l.Id) && l.GrupoId == grupoId);

    if (quantidadeValida != ids.Count)
        throw new ValidacaoException(
            "LOJAS_FORA_DO_GRUPO",
            "Uma ou mais lojas não pertencem ao grupo informado.",
            "lojaIds");
    }
}
