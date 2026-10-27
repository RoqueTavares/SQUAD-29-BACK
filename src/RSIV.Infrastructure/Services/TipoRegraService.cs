using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.TiposRegra;
using RSIV.Application.TiposRegra.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class TipoRegraService(AppDbContext db) : ITipoRegraService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<TipoRegraResponse> CriarAsync(CriarTipoRegraRequest request)
    {
        var codigo = request.Codigo.Trim().ToUpperInvariant();
        await GarantirCodigoDisponivelAsync(codigo, idIgnorado: null);

        var agora = DateTime.UtcNow;
        var tipo = new TipoRegra
        {
            Id = Guid.NewGuid(),
            Codigo = codigo,
            Nome = request.Nome.Trim(),
            Descricao = request.Descricao?.Trim(),
            Ativo = request.Ativo,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.TiposRegra.Add(tipo);
        await db.SaveChangesAsync();
        return ToResponse(tipo);
    }

    public async Task<PagedResult<TipoRegraResponse>> ListarAsync(int page, int pageSize, bool? ativo)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.TiposRegra.AsQueryable();
        if (ativo.HasValue)
            query = query.Where(t => t.Ativo == ativo.Value);

        var total = await query.CountAsync();
        var tipos = await query
            .OrderBy(t => t.Nome)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<TipoRegraResponse>(tipos.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<TipoRegraResponse> ObterPorIdAsync(Guid id) => ToResponse(await BuscarAsync(id));

    public async Task<TipoRegraResponse> AtualizarAsync(Guid id, AtualizarTipoRegraRequest request)
    {
        var tipo = await BuscarAsync(id);

        if (request.Nome is not null) tipo.Nome = request.Nome.Trim();
        if (request.Descricao is not null) tipo.Descricao = request.Descricao.Trim();
        if (request.Ativo.HasValue) tipo.Ativo = request.Ativo.Value;
        tipo.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ToResponse(tipo);
    }

    public async Task ExcluirAsync(Guid id)
    {
        var tipo = await BuscarAsync(id);
        db.TiposRegra.Remove(tipo);
        await db.SaveChangesAsync();
    }

    private async Task GarantirCodigoDisponivelAsync(string codigo, Guid? idIgnorado)
    {
        var emUso = await db.TiposRegra.AnyAsync(t => t.Codigo == codigo && t.Id != idIgnorado);
        if (emUso)
            throw new ConflitoException("CODIGO_JA_CADASTRADO", "Já existe um tipo de regra com este código.", "codigo");
    }

    private async Task<TipoRegra> BuscarAsync(Guid id) =>
        await db.TiposRegra.FindAsync(id)
        ?? throw new NaoEncontradoException("TIPO_REGRA_NAO_ENCONTRADO", "Tipo de regra não encontrado.");

    private static TipoRegraResponse ToResponse(TipoRegra t) =>
        new(t.Id, t.Codigo, t.Nome, t.Descricao, t.Ativo, t.CreatedAt, t.UpdatedAt);
}
