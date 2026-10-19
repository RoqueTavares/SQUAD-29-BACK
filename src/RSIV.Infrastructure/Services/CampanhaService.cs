using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Entities;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CampanhaService(AppDbContext db) : ICampanhaService
{
    private static readonly HashSet<string> StatusEditaveis =
    [
        StatusCampanha.Rascunho,
        StatusCampanha.AguardandoAnalise
    ];

    public async Task<CampanhaResponse> CriarAsync(CriarCampanhaRequest request)
    {
        var campanha = new Campanha
        {
            id = Guid.NewGuid(),
            nome = request.Nome,
            data_inicio = request.DataInicio,
            data_fim = request.DataFim,
            status = StatusCampanha.AguardandoAnalise,
            grupo_lojas_id = request.GrupoLojasId,
            tipo_beneficio_id = request.TipoBeneficioId,
            created_at = DateTime.UtcNow,
            updated_at = DateTime.UtcNow
        };

        db.Campanhas.Add(campanha);

        foreach (var lojaId in request.LojaIds)
            db.CampanhaLojas.Add(new CampanhaLoja { campanha_id = campanha.id, loja_id = lojaId });

        foreach (var canalId in request.CanalIds)
            db.CampanhaCanais.Add(new CampanhaCanal { campanha_id = campanha.id, canal_id = canalId });

        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }

    public async Task<PagedResult<CampanhaResponse>> ListarAsync(int page, int pageSize, string? status)
    {
        var query = db.Campanhas.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(c => c.status == status);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.created_at)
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

        if (!StatusEditaveis.Contains(campanha.status))
            throw new ConflitoException("CAMPANHA_NAO_EDITAVEL",
                $"Campanha com status '{campanha.status}' não pode ser editada.");

        if (request.Nome is not null) campanha.nome = request.Nome;
        if (request.DataInicio is not null) campanha.data_inicio = request.DataInicio.Value;
        if (request.DataFim is not null) campanha.data_fim = request.DataFim.Value;
        if (request.GrupoLojasId is not null) campanha.grupo_lojas_id = request.GrupoLojasId.Value;
        if (request.TipoBeneficioId is not null) campanha.tipo_beneficio_id = request.TipoBeneficioId.Value;
        campanha.updated_at = DateTime.UtcNow;

        if (request.LojaIds is not null)
        {
            var antigas = db.CampanhaLojas.Where(cl => cl.campanha_id == id);
            db.CampanhaLojas.RemoveRange(antigas);
            foreach (var lojaId in request.LojaIds)
                db.CampanhaLojas.Add(new CampanhaLoja { campanha_id = id, loja_id = lojaId });
        }

        if (request.CanalIds is not null)
        {
            var antigas = db.CampanhaCanais.Where(cc => cc.campanha_id == id);
            db.CampanhaCanais.RemoveRange(antigas);
            foreach (var canalId in request.CanalIds)
                db.CampanhaCanais.Add(new CampanhaCanal { campanha_id = id, canal_id = canalId });
        }

        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }

    public async Task<CampanhaResponse?> AlterarStatusAsync(Guid id, AlterarStatusRequest request)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        if (campanha is null) return null;

        campanha.status = request.NovoStatus;
        campanha.updated_at = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await ToResponseAsync(campanha);
    }

    public async Task<bool> ExcluirAsync(Guid id)
    {
        var campanha = await db.Campanhas.FindAsync(id);
        if (campanha is null) return false;

        if (campanha.status != StatusCampanha.Rascunho && campanha.status != StatusCampanha.AguardandoAnalise)
            throw new ConflitoException("CAMPANHA_NAO_EXCLUIVEL",
                $"Campanha com status '{campanha.status}' não pode ser excluída.");

        db.Campanhas.Remove(campanha);
        await db.SaveChangesAsync();
        return true;
    }

    private async Task<CampanhaResponse> ToResponseAsync(Campanha campanha)
    {
        var lojaIds = await db.CampanhaLojas
            .Where(cl => cl.campanha_id == campanha.id)
            .Select(cl => cl.loja_id)
            .ToListAsync();

        var canalIds = await db.CampanhaCanais
            .Where(cc => cc.campanha_id == campanha.id)
            .Select(cc => cc.canal_id)
            .ToListAsync();

        return new CampanhaResponse(
            campanha.id,
            campanha.nome,
            campanha.data_inicio,
            campanha.data_fim,
            campanha.status,
            campanha.grupo_lojas_id,
            campanha.tipo_beneficio_id,
            lojaIds,
            canalIds,
            campanha.created_at,
            campanha.updated_at
        );
    }
}
