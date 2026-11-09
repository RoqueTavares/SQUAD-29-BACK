using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Lojas;
using RSIV.Application.Lojas.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class LojaService(AppDbContext db) : ILojaService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<LojaResponse> CriarAsync(CriarLojaRequest request)
    {
        var nome = request.Nome.Trim();
        if (nome.Length == 0)
            throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");

        await GarantirGrupoExistenteAsync(request.GrupoId);

        var agora = DateTime.UtcNow;
        var loja = new Loja
        {
            Id = Guid.NewGuid(),
            GrupoId = request.GrupoId,
            Nome = nome,
            Cnpj = string.IsNullOrWhiteSpace(request.Cnpj) ? null : request.Cnpj.Trim(),
            Status = request.Status.Trim(),
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.Lojas.Add(loja);
        await db.SaveChangesAsync();
        return ToResponse(loja);
    }

    public async Task<PagedResult<LojaResponse>> ListarAsync(int page, int pageSize, Guid? grupoId)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.Lojas.AsQueryable();
        if (grupoId.HasValue)
            query = query.Where(l => l.GrupoId == grupoId.Value);

        var total = await query.CountAsync();
        var lojas = await query
            .OrderBy(l => l.Nome)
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

        if (request.Nome is not null)
        {
            var nome = request.Nome.Trim();
            if (nome.Length == 0)
                throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");
            loja.Nome = nome;
        }

        if (request.Cnpj is not null) loja.Cnpj = string.IsNullOrWhiteSpace(request.Cnpj) ? null : request.Cnpj.Trim();
        if (request.Status is not null) loja.Status = request.Status.Trim();
        loja.UpdatedAt = DateTime.UtcNow;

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

    private async Task GarantirGrupoExistenteAsync(Guid grupoId)
    {
        var existe = await db.GruposLojas.AnyAsync(g => g.Id == grupoId);
        if (!existe)
            throw new NaoEncontradoException("GRUPO_NAO_ENCONTRADO", "Grupo de lojas não encontrado.");
    }

    private static LojaResponse ToResponse(Loja l) =>
        new(l.Id, l.GrupoId, l.Nome, l.Cnpj, l.Status, l.CreatedAt, l.UpdatedAt);
}
