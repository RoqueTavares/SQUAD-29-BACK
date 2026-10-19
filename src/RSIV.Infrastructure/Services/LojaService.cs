using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Lojas;
using RSIV.Application.Lojas.DTOs;
using RSIV.Domain.Entities;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class LojaService(AppDbContext db) : ILojaService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<LojaResponse> CriarAsync(CriarLojaRequest request)
    {
        var loja = new Loja
        {
            id = Guid.NewGuid(),
            nome = request.Nome!.Trim(),
            grupo_lojas_id = request.GrupoLojasId!.Value
        };

        db.Lojas.Add(loja);
        await db.SaveChangesAsync();
        return ToResponse(loja);
    }

    public async Task<PagedResult<LojaResponse>> ListarAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.Lojas.OrderBy(l => l.nome);
        var total = await query.CountAsync();
        var lojas = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<LojaResponse>(lojas.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<LojaResponse?> ObterPorIdAsync(Guid id)
    {
        var loja = await db.Lojas.FindAsync(id);
        return loja is null ? null : ToResponse(loja);
    }

    public async Task<LojaResponse?> AtualizarAsync(Guid id, AtualizarLojaRequest request)
    {
        var loja = await db.Lojas.FindAsync(id);
        if (loja is null) return null;

        if (request.Nome is not null) loja.nome = request.Nome.Trim();
        if (request.GrupoLojasId is not null) loja.grupo_lojas_id = request.GrupoLojasId.Value;

        await db.SaveChangesAsync();
        return ToResponse(loja);
    }

    public async Task<bool> ExcluirAsync(Guid id)
    {
        var loja = await db.Lojas.FindAsync(id);
        if (loja is null) return false;

        db.Lojas.Remove(loja);
        await db.SaveChangesAsync();
        return true;
    }

    private static LojaResponse ToResponse(Loja loja) => new(loja.id, loja.nome, loja.grupo_lojas_id);
}
