using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CampanhaService(AppDbContext db, ICampanhaPublicacaoValidator? validadorPublicacao = null) : ICampanhaService
{
    private const int TamanhoMaximoPagina = 100;

    private static readonly HashSet<string> StatusEditaveis =
    [
        StatusCampanha.Rascunho,
        StatusCampanha.AguardandoAnalise
    ];

    public async Task<CampanhaResponse> CriarAsync(CriarCampanhaRequest request, Guid? solicitanteId = null)
    {
        var nome = request.Nome?.Trim() ?? string.Empty;
        ValidarNome(nome);
        ValidarPeriodo(request.DataInicio, request.DataFim);
        ValidarFimNaoVencido(request.DataFim);
        ValidarValorMaximoDesconto(request.ValorMaximoDesconto);
        request = request with { LojaIds = request.LojaIds ?? [], CanalIds = request.CanalIds ?? [] };
        var tipoBeneficio = await ObterTipoBeneficioAsync(request.TipoBeneficioId);
        ValidarValorBeneficio(request.ValorBeneficio, tipoBeneficio.UnidadeValor);
        await ValidarLojasDoGrupoAsync(request.GrupoLojasId, request.LojaIds);
        await ValidarCanaisAsync(request.CanalIds);

        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            DataInicio = request.DataInicio,
            DataFim = request.DataFim,
            Status = StatusCampanha.AguardandoAnalise,
            GrupoId = request.GrupoLojasId,
            TipoBeneficioId = request.TipoBeneficioId,
            ValorBeneficio = request.ValorBeneficio,
            ValorMaximoDesconto = request.ValorMaximoDesconto,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Campanhas.Add(campanha);

        foreach (var lojaId in request.LojaIds.Distinct())
            db.CampanhasLojas.Add(new CampanhaLoja { CampanhaId = campanha.Id, LojaId = lojaId });

        foreach (var canalId in request.CanalIds.Distinct())
            db.CampanhasCanais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = canalId });

        // A campanha nasce "Aguardando análise": sem a solicitação ela nunca apareceria para o gestor decidir.
        if (solicitanteId is { } solicitante && await db.Usuarios.AnyAsync(u => u.Id == solicitante))
        {
            db.SolicitacoesPublicacao.Add(new SolicitacaoPublicacao
            {
                Id = Guid.NewGuid(),
                CampanhaId = campanha.Id,
                SolicitanteId = solicitante,
                Status = StatusCampanha.AguardandoAnalise,
                DataSolicitacao = campanha.CreatedAt
            });
        }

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

        var responses = await ToResponsesAsync(items);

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

        if (request.Nome is not null)
            ValidarNome(request.Nome.Trim());
        ValidarPeriodo(request.DataInicio ?? campanha.DataInicio, request.DataFim ?? campanha.DataFim);
        if (request.DataFim is { } novoFim && novoFim != campanha.DataFim)
            ValidarFimNaoVencido(novoFim);
        ValidarValorMaximoDesconto(request.ValorMaximoDesconto);

        var tipoFinal = await ObterTipoBeneficioAsync(request.TipoBeneficioId ?? campanha.TipoBeneficioId);
        ValidarValorBeneficio(request.ValorBeneficio ?? campanha.ValorBeneficio, tipoFinal.UnidadeValor);
        if (request.CanalIds is not null)
            await ValidarCanaisAsync(request.CanalIds);

        var grupoIdFinal = request.GrupoLojasId ?? campanha.GrupoId;

        var lojasAtuais = await db.CampanhasLojas
            .Where(cl => cl.CampanhaId == id)
            .Select(cl => cl.LojaId)
            .ToListAsync();

        var lojaIdsFinais = (request.LojaIds ?? lojasAtuais).Distinct().ToList();

        await ValidarLojasDoGrupoAsync(grupoIdFinal, lojaIdsFinais);

        if (request.Nome is not null) campanha.Nome = request.Nome.Trim();
        if (request.DataInicio is not null) campanha.DataInicio = request.DataInicio.Value;
        if (request.DataFim is not null) campanha.DataFim = request.DataFim.Value;
        if (request.GrupoLojasId is not null) campanha.GrupoId = request.GrupoLojasId.Value;
        if (request.TipoBeneficioId is not null) campanha.TipoBeneficioId = request.TipoBeneficioId.Value;
        if (request.ValorBeneficio is not null)
            campanha.ValorBeneficio = request.ValorBeneficio;
        if (request.ValorMaximoDesconto is not null)
            campanha.ValorMaximoDesconto = request.ValorMaximoDesconto;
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

            foreach (var canalId in request.CanalIds.Distinct())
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

        var solicitacoes = await db.SolicitacoesPublicacao.Where(s => s.CampanhaId == id).ToListAsync();
        db.SolicitacoesPublicacao.RemoveRange(solicitacoes);
        db.Campanhas.Remove(campanha);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<CampanhaResponse?> InativarAsync(Guid id)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        if (campanha is null) return null;

        if (campanha.Status == StatusCampanha.Inativa)
            throw new ConflitoException("CAMPANHA_JA_INATIVA", "A campanha já está inativa.");

        if (campanha.DataPublicacao is null
            || (campanha.Status != StatusCampanha.Aprovada && campanha.Status != StatusCampanha.Ativa))
            throw new ConflitoException("CAMPANHA_NAO_PUBLICADA",
                $"Somente campanhas publicadas podem ser inativadas. Status atual: '{campanha.Status}'.");

        campanha.Status = StatusCampanha.Inativa;
        campanha.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }

    public async Task<CampanhaResponse?> ReativarAsync(Guid id)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        if (campanha is null) return null;

        if (campanha.Status != StatusCampanha.Inativa)
            throw new ConflitoException("CAMPANHA_NAO_INATIVA",
                $"Somente campanhas inativas podem ser reativadas. Status atual: '{campanha.Status}'.");

        if (campanha.DataPublicacao is null)
            throw new ConflitoException("CAMPANHA_NAO_PUBLICADA", "Somente campanhas publicadas podem ser reativadas.");

        if (DateTime.UtcNow.Date > campanha.DataFim.Date)
            throw new ConflitoException("CAMPANHA_ENCERRADA",
                "A campanha já terminou e não pode ser reativada. Crie uma nova campanha.");

        campanha.Status = StatusCampanha.Aprovada;
        campanha.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }

    public async Task<CampanhaResponse?> ReenviarAsync(Guid id, Guid solicitanteId)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        if (campanha is null) return null;

        if (campanha.Status != StatusCampanha.Rejeitada)
            throw new ConflitoException("CAMPANHA_NAO_REJEITADA",
                $"Somente campanhas rejeitadas podem ser reenviadas. Status atual: '{campanha.Status}'.");

        if (!await db.Usuarios.AnyAsync(u => u.Id == solicitanteId))
            throw new NaoEncontradoException("USUARIO_NAO_ENCONTRADO", "Usuário solicitante não encontrado.");

        var pendencias = await (validadorPublicacao ?? new CampanhaPublicacaoValidator(db)).ValidarAsync(id);
        if (pendencias.Count > 0)
            throw new ValidacaoException(pendencias);

        var agora = DateTime.UtcNow;
        campanha.Status = StatusCampanha.AguardandoAnalise;
        campanha.JustificativaRejeicao = null;
        campanha.DataDecisao = null;
        campanha.GestorId = null;
        campanha.UpdatedAt = agora;

        db.SolicitacoesPublicacao.Add(new SolicitacaoPublicacao
        {
            Id = Guid.NewGuid(),
            CampanhaId = id,
            SolicitanteId = solicitanteId,
            Status = StatusCampanha.AguardandoAnalise,
            DataSolicitacao = agora
        });

        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }

    private async Task<CampanhaResponse> ToResponseAsync(Campanha campanha) =>
        (await ToResponsesAsync([campanha]))[0];

    // Carrega lojas e canais de todas as campanhas da página em 2 consultas (evita N+1).
    private async Task<List<CampanhaResponse>> ToResponsesAsync(IReadOnlyList<Campanha> campanhas)
    {
        var ids = campanhas.Select(c => c.Id).ToList();

        var lojas = (await db.CampanhasLojas
                .Where(cl => ids.Contains(cl.CampanhaId))
                .Select(cl => new { cl.CampanhaId, cl.LojaId })
                .ToListAsync())
            .ToLookup(x => x.CampanhaId, x => x.LojaId);

        var canais = (await db.CampanhasCanais
                .Where(cc => ids.Contains(cc.CampanhaId))
                .Select(cc => new { cc.CampanhaId, cc.CanalId })
                .ToListAsync())
            .ToLookup(x => x.CampanhaId, x => x.CanalId);

        return campanhas
            .Select(c => ParaResponse(c, lojas[c.Id].ToList(), canais[c.Id].ToList()))
            .ToList();
    }

    private static CampanhaResponse ParaResponse(Campanha campanha, List<Guid> lojaIds, List<Guid> canalIds)
    {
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
            campanha.ValorBeneficio,
            campanha.JustificativaRejeicao,
            campanha.ValorMaximoDesconto
        );
    }

    private static void ValidarNome(string nome)
    {
        if (nome.Length == 0)
            throw new ValidacaoException("NOME_OBRIGATORIO", "O nome da campanha é obrigatório.", "nome");
        if (nome.Length > 200)
            throw new ValidacaoException("NOME_INVALIDO", "O nome da campanha deve ter no máximo 200 caracteres.", "nome");
    }

    private static void ValidarPeriodo(DateTime inicio, DateTime fim)
    {
        if (fim < inicio)
            throw new ValidacaoException("PERIODO_INVALIDO",
                "A data de fim não pode ser anterior à data de início.", "dataFim");
    }

    // O início pode ser anterior a hoje, mas o fim não: criar uma campanha já vencida não faz sentido.
    private static void ValidarFimNaoVencido(DateTime fim)
    {
        if (fim.Date < DateTime.UtcNow.Date)
            throw new ValidacaoException("DATA_FIM_NO_PASSADO",
                "A data de fim não pode ser anterior a hoje: a campanha já nasceria vencida.", "dataFim");
    }

    private static void ValidarValorMaximoDesconto(decimal? valorMaximo)
    {
        if (valorMaximo is <= 0)
            throw new ValidacaoException("VALOR_MAXIMO_DESCONTO_INVALIDO",
                "O valor máximo de desconto deve ser maior que zero.", "valorMaximoDesconto");

        if (valorMaximo is >= 1_000_000_000_000m)
            throw new ValidacaoException("VALOR_MAXIMO_DESCONTO_INVALIDO",
                "O valor máximo de desconto excede o limite permitido.", "valorMaximoDesconto");
    }

    private static void ValidarValorBeneficio(decimal? valor, string? unidadeValor)
    {
        if (valor is < 0)
            throw new ValidacaoException("VALOR_BENEFICIO_INVALIDO",
                "O valor do benefício não pode ser negativo.", "valorBeneficio");

        if (valor is > 100 && string.Equals(unidadeValor, CalculadoraDesconto.Percentual, StringComparison.OrdinalIgnoreCase))
            throw new ValidacaoException("VALOR_BENEFICIO_INVALIDO",
                "O desconto percentual não pode passar de 100%.", "valorBeneficio");

        if (valor is >= 1_000_000_000_000m)
            throw new ValidacaoException("VALOR_BENEFICIO_INVALIDO",
                "O valor do benefício excede o limite permitido.", "valorBeneficio");
    }

    private async Task<TipoBeneficio> ObterTipoBeneficioAsync(Guid tipoBeneficioId) =>
        await db.TiposBeneficio.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tipoBeneficioId)
        ?? throw new ValidacaoException("TIPO_BENEFICIO_NAO_ENCONTRADO",
            "Tipo de benefício não encontrado.", "tipoBeneficioId");

    private async Task ValidarCanaisAsync(IEnumerable<Guid> canalIds)
    {
        var ids = canalIds.Distinct().ToList();
        if (ids.Count == 0) return;

        var existentes = await db.Canais.CountAsync(c => ids.Contains(c.Id));
        if (existentes != ids.Count)
            throw new ValidacaoException("CANAL_NAO_ENCONTRADO",
                "Um ou mais canais informados não existem.", "canalIds");
    }

    private static SituacaoCampanha CalcularSituacao(Campanha campanha, DateTime hoje) =>
        SituacaoCampanhaRegras.Calcular(campanha, hoje);

    // Mesma regra de CalcularSituacao, traduzida para SQL pelo EF.
    private static Expression<Func<Campanha, bool>> PredicadoSituacao(SituacaoCampanha situacao, DateTime hoje) =>
        situacao switch
        {
            SituacaoCampanha.Inativa => c => c.DataPublicacao == null || c.Status == StatusCampanha.Inativa,
            SituacaoCampanha.Agendada => c => c.DataPublicacao != null && c.Status != StatusCampanha.Inativa && hoje < c.DataInicio.Date,
            SituacaoCampanha.Ativa => SituacaoCampanhaRegras.PredicadoAtiva(hoje),
            _ => c => c.DataPublicacao != null && c.Status != StatusCampanha.Inativa && hoje > c.DataFim.Date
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
