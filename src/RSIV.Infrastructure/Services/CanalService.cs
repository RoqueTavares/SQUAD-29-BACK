using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Canais;
using RSIV.Application.Canais.DTOs;
using RSIV.Domain.Entities;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CanalService(AppDbContext db) : ICanalService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<CanalResponse> CriarAsync(CriarCanalRequest request)
    {
        var canal = new Canal
        {
            id = Guid.NewGuid(),
            nome = request.Nome!.Trim()
        };

        db.Canais.Add(canal);
        await db.SaveChangesAsync();
        return ToResponse(canal);
    }

    public async Task<PagedResult<CanalResponse>> ListarAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.Canais.OrderBy(c => c.nome);
        var total = await query.CountAsync();
        var canais = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<CanalResponse>(canais.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<CanalResponse?> ObterPorIdAsync(Guid id)
    {
        var canal = await db.Canais.FindAsync(id);
        return canal is null ? null : ToResponse(canal);
    }

    public async Task<CanalResponse?> AtualizarAsync(Guid id, AtualizarCanalRequest request)
    {
        var canal = await db.Canais.FindAsync(id);
        if (canal is null) return null;

        if (request.Nome is not null) canal.nome = request.Nome.Trim();

        await db.SaveChangesAsync();
        return ToResponse(canal);
    }

    public async Task<bool> ExcluirAsync(Guid id)
    {
        var canal = await db.Canais.FindAsync(id);
        if (canal is null) return false;

        db.Canais.Remove(canal);
        await db.SaveChangesAsync();
        return true;
    }

    private static CanalResponse ToResponse(Canal canal) => new(canal.id, canal.nome);
}
