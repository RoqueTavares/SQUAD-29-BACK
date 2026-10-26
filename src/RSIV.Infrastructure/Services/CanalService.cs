using Microsoft.EntityFrameworkCore;
using RSIV.Application.Canais;
using RSIV.Application.Canais.DTOs;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CanalService(AppDbContext db) : ICanalService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<CanalResponse> CriarAsync(CriarCanalRequest request)
    {
        var nome = request.Nome.Trim();
        if (nome.Length == 0)
            throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");

        var agora = DateTime.UtcNow;
        var canal = new Canal
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Status = request.Status.Trim(),
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.Canais.Add(canal);
        await db.SaveChangesAsync();
        return ToResponse(canal);
    }

    public async Task<PagedResult<CanalResponse>> ListarAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var total = await db.Canais.CountAsync();
        var canais = await db.Canais
            .OrderBy(c => c.Nome)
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

        if (request.Nome is not null)
        {
            var nome = request.Nome.Trim();
            if (nome.Length == 0)
                throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");
            canal.Nome = nome;
        }

        if (request.Status is not null) canal.Status = request.Status.Trim();
        canal.UpdatedAt = DateTime.UtcNow;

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

    private static CanalResponse ToResponse(Canal c) =>
        new(c.Id, c.Nome, c.Status, c.CreatedAt, c.UpdatedAt);
}
