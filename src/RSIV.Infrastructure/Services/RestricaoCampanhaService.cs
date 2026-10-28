using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class RestricaoCampanhaService(AppDbContext db) : IRestricaoCampanhaService
{
    public async Task<RestricaoResponse> CriarAsync(Guid campanhaId, SalvarRestricaoRequest request)
    {
        await ObterCampanhaEditavelAsync(campanhaId);

        if (await db.RestricoesCampanha.AnyAsync(r => r.CampanhaId == campanhaId))
            throw new ConflitoException("RESTRICAO_JA_EXISTE", "Esta campanha já possui uma restrição configurada.");

        var canais = await ValidarAsync(request);

        var restricao = new RestricaoCampanha
        {
            Id = Guid.NewGuid(),
            CampanhaId = campanhaId,
            ValorMinimo = request.ValorMinimo,
            LimiteUsoCliente = request.LimiteUsoCliente,
            DataInicioValidade = request.DataInicioValidade,
            DataFimValidade = request.DataFimValidade
        };

        db.RestricoesCampanha.Add(restricao);

        if (request.Canais is not null)
            await SubstituirCanaisAsync(campanhaId, canais);

        await db.SaveChangesAsync();
        return await ToResponseAsync(restricao);
    }

    public async Task<RestricaoResponse> AtualizarAsync(Guid campanhaId, SalvarRestricaoRequest request)
    {
        await ObterCampanhaEditavelAsync(campanhaId);

        var restricao = await db.RestricoesCampanha
            .SingleOrDefaultAsync(r => r.CampanhaId == campanhaId)
            ?? throw new NaoEncontradoException("RESTRICAO_NAO_ENCONTRADA", "Restrição não encontrada.");

        var canais = await ValidarAsync(request);

        restricao.ValorMinimo = request.ValorMinimo;
        restricao.LimiteUsoCliente = request.LimiteUsoCliente;
        restricao.DataInicioValidade = request.DataInicioValidade;
        restricao.DataFimValidade = request.DataFimValidade;

        if (request.Canais is not null)
            await SubstituirCanaisAsync(campanhaId, canais);

        await db.SaveChangesAsync();
        return await ToResponseAsync(restricao);
    }

    public async Task<RestricaoResponse> ObterAsync(Guid campanhaId)
    {
        await ObterCampanhaAsync(campanhaId);

        var restricao = await db.RestricoesCampanha
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.CampanhaId == campanhaId)
            ?? throw new NaoEncontradoException("RESTRICAO_NAO_ENCONTRADA", "Restrição não encontrada.");

        return await ToResponseAsync(restricao);
    }

    private async Task<Campanha> ObterCampanhaEditavelAsync(Guid campanhaId)
    {
        var campanha = await ObterCampanhaAsync(campanhaId);

        if (campanha.DataPublicacao is not null ||
            campanha.Status == StatusCampanha.Ativa ||
            campanha.Status == StatusCampanha.Inativa)
            throw new ConflitoException(
                "RESTRICAO_NAO_EDITAVEL",
                "As restrições só podem ser editadas antes da publicação da campanha.");

        return campanha;
    }

    private async Task<Campanha> ObterCampanhaAsync(Guid campanhaId) =>
        await db.Campanhas.FindAsync(campanhaId)
        ?? throw new NaoEncontradoException("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada.");

    private async Task<List<Guid>> ValidarAsync(SalvarRestricaoRequest request)
    {
        var erros = new List<ErroDetalhe>();

        if (request.ValorMinimo is < 0)
            erros.Add(new ErroDetalhe(
                "valorMinimo", "VALOR_MINIMO_INVALIDO", "O valor mínimo deve ser maior ou igual a zero."));

        if (request.LimiteUsoCliente is < 1)
            erros.Add(new ErroDetalhe(
                "limiteUsoCliente", "LIMITE_USO_INVALIDO", "O limite de uso por cliente deve ser maior ou igual a 1."));

        if (request.DataInicioValidade > request.DataFimValidade)
            erros.Add(new ErroDetalhe(
                "dataFimValidade", "PERIODO_INVALIDO", "A data de início não pode ser posterior à data de fim."));

        var canais = request.Canais?.Distinct().ToList() ?? [];

        if (canais.Count > 0)
        {
            var existentes = await db.Canais
                .Where(c => canais.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();
            var inexistentes = canais.Except(existentes).ToList();

            if (inexistentes.Count > 0)
                erros.Add(new ErroDetalhe(
                    "canais",
                    "CANAL_NAO_ENCONTRADO",
                    $"Canal(is) não encontrado(s): {string.Join(", ", inexistentes)}."));
        }

        if (erros.Count > 0)
            throw new ValidacaoException(erros);

        return canais;
    }

    private async Task SubstituirCanaisAsync(Guid campanhaId, IReadOnlyCollection<Guid> canais)
    {
        var atuais = await db.CampanhasCanais
            .Where(cc => cc.CampanhaId == campanhaId)
            .ToListAsync();

        db.CampanhasCanais.RemoveRange(atuais.Where(cc => !canais.Contains(cc.CanalId)));

        var existentes = atuais.Select(cc => cc.CanalId).ToHashSet();
        foreach (var canalId in canais.Where(id => !existentes.Contains(id)))
            db.CampanhasCanais.Add(new CampanhaCanal { CampanhaId = campanhaId, CanalId = canalId });
    }

    private async Task<RestricaoResponse> ToResponseAsync(RestricaoCampanha restricao)
    {
        var canais = await db.CampanhasCanais
            .AsNoTracking()
            .Where(cc => cc.CampanhaId == restricao.CampanhaId)
            .OrderBy(cc => cc.Canal.Nome)
            .Select(cc => new CanalRestricaoResponse(cc.Canal.Id, cc.Canal.Nome))
            .ToListAsync();

        return new RestricaoResponse(
            restricao.CampanhaId,
            restricao.ValorMinimo,
            restricao.LimiteUsoCliente,
            restricao.DataInicioValidade,
            restricao.DataFimValidade,
            canais);
    }
}
