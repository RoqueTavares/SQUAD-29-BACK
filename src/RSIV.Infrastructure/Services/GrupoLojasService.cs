using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.GruposLojas;
using RSIV.Application.GruposLojas.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class GrupoLojasService(AppDbContext db) : IGrupoLojasService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<GrupoLojasResponse> CriarAsync(CriarGrupoLojasRequest request)
    {
        var nome = await NomeValidoAsync(request.Nome, idIgnorado: null);

        var agora = DateTime.UtcNow;

        var grupo = new GrupoLojas
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.GruposLojas.Add(grupo);
        await db.SaveChangesAsync();

        return ToResponse(grupo);
    }

    public async Task<PagedResult<GrupoLojasResponse>> ListarAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var total = await db.GruposLojas.CountAsync();

        var grupos = await db.GruposLojas
            .OrderBy(g => g.Nome)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<GrupoLojasResponse>(
            grupos.Select(ToResponse).ToList(),
            total,
            page,
            pageSize);
    }

    public async Task<GrupoLojasResponse?> ObterPorIdAsync(Guid id)
    {
        var grupo = await db.GruposLojas.FindAsync(id);

        return grupo is null ? null : ToResponse(grupo);
    }

    public async Task<GrupoLojasResponse?> AtualizarAsync(
        Guid id,
        AtualizarGrupoLojasRequest request)
    {
        var grupo = await db.GruposLojas.FindAsync(id);

        if (grupo is null)
            return null;

        if (request.Nome is not null)
        {
            grupo.Nome = await NomeValidoAsync(request.Nome, idIgnorado: id);
        }

        grupo.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return ToResponse(grupo);
    }

    public async Task<bool> ExcluirAsync(Guid id)
    {
        var grupo = await db.GruposLojas
            .Include(g => g.Lojas)
            .Include(g => g.Campanhas)
            .Include(g => g.Usuarios)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grupo is null)
            return false;

        if (grupo.Lojas.Count > 0 ||
            grupo.Campanhas.Count > 0 ||
            grupo.Usuarios.Count > 0)
        {
            throw new ConflitoException(
                "GRUPO_COM_VINCULOS",
                "Não é possível excluir um grupo que possui lojas, campanhas ou usuários vinculados.");
        }

        db.GruposLojas.Remove(grupo);
        await db.SaveChangesAsync();

        return true;
    }

    private async Task<string> NomeValidoAsync(string? entrada, Guid? idIgnorado)
    {
        var nome = entrada?.Trim() ?? string.Empty;

        if (nome.Length == 0)
            throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");
        if (nome.Length > 200)
            throw new ValidacaoException("CAMPO_INVALIDO", "O nome deve ter no máximo 200 caracteres.", "nome");

        var minusculo = nome.ToLower();
        if (await db.GruposLojas.AnyAsync(g => g.Id != idIgnorado && g.Nome.ToLower() == minusculo))
            throw new ConflitoException("GRUPO_NOME_DUPLICADO", "Já existe um grupo de lojas com este nome.", "nome");

        return nome;
    }

    private static GrupoLojasResponse ToResponse(GrupoLojas grupo) =>
        new(
            grupo.Id,
            grupo.Nome,
            grupo.CreatedAt,
            grupo.UpdatedAt);
}