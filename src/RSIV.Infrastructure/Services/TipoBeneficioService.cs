using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.TiposBeneficio;
using RSIV.Application.TiposBeneficio.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class TipoBeneficioService(AppDbContext db) : ITipoBeneficioService
{
    private static readonly HashSet<string> UnidadesValidas = ["PERCENTUAL", "MONETARIO", "PONTOS", "UNIDADE"];
    private const int TamanhoMaximoPagina = 100;

    public async Task<TipoBeneficioResponse> CriarAsync(CriarTipoBeneficioRequest request)
    {
        var codigo = request.Codigo.Trim().ToUpperInvariant();
        ValidarUnidadeValor(request.UnidadeValor);
        await GarantirCodigoDisponivelAsync(codigo, idIgnorado: null);

        var agora = DateTime.UtcNow;
        var tipo = new TipoBeneficio
        {
            Id = Guid.NewGuid(),
            Codigo = codigo,
            Nome = request.Nome.Trim(),
            Descricao = request.Descricao?.Trim(),
            UnidadeValor = request.UnidadeValor?.Trim().ToUpperInvariant(),
            Ativo = request.Ativo,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.TiposBeneficio.Add(tipo);
        await db.SaveChangesAsync();
        return ToResponse(tipo);
    }

    public async Task<PagedResult<TipoBeneficioResponse>> ListarAsync(int page, int pageSize, bool? ativo)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.TiposBeneficio.AsQueryable();
        if (ativo.HasValue)
            query = query.Where(t => t.Ativo == ativo.Value);

        var total = await query.CountAsync();
        var tipos = await query
            .OrderBy(t => t.Nome)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<TipoBeneficioResponse>(tipos.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<TipoBeneficioResponse> ObterPorIdAsync(Guid id) => ToResponse(await BuscarAsync(id));

    public async Task<TipoBeneficioResponse> AtualizarAsync(Guid id, AtualizarTipoBeneficioRequest request)
    {
        var tipo = await BuscarAsync(id);

        if (request.Nome is not null) tipo.Nome = request.Nome.Trim();
        if (request.Descricao is not null) tipo.Descricao = request.Descricao.Trim();
        if (request.UnidadeValor is not null)
        {
            ValidarUnidadeValor(request.UnidadeValor);
            var novaUnidade = request.UnidadeValor.Trim().ToUpperInvariant();

            // Trocar a unidade de um tipo já usado mudaria o desconto de campanhas publicadas
            // (ex.: MONETARIO 500 virando PERCENTUAL 500 = 100% de desconto), sem nova aprovação.
            if (novaUnidade != tipo.UnidadeValor && await db.Campanhas.AnyAsync(c => c.TipoBeneficioId == id))
                throw new ConflitoException("TIPO_BENEFICIO_EM_USO",
                    "A unidade não pode ser alterada: há campanhas usando este tipo de benefício.", "unidadeValor");

            tipo.UnidadeValor = novaUnidade;
        }
        if (request.Ativo.HasValue) tipo.Ativo = request.Ativo.Value;
        tipo.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ToResponse(tipo);
    }

    public async Task ExcluirAsync(Guid id)
    {
        var tipo = await BuscarAsync(id);
        db.TiposBeneficio.Remove(tipo);
        await db.SaveChangesAsync();
    }

    private static void ValidarUnidadeValor(string? unidade)
    {
        if (unidade is not null && !UnidadesValidas.Contains(unidade.Trim().ToUpperInvariant()))
            throw new ValidacaoException("CAMPO_INVALIDO",
                $"unidadeValor deve ser um dos valores: {string.Join(", ", UnidadesValidas)}.", "unidadeValor");
    }

    private async Task GarantirCodigoDisponivelAsync(string codigo, Guid? idIgnorado)
    {
        var emUso = await db.TiposBeneficio.AnyAsync(t => t.Codigo == codigo && t.Id != idIgnorado);
        if (emUso)
            throw new ConflitoException("CODIGO_JA_CADASTRADO", "Já existe um tipo de benefício com este código.", "codigo");
    }

    private async Task<TipoBeneficio> BuscarAsync(Guid id) =>
        await db.TiposBeneficio.FindAsync(id)
        ?? throw new NaoEncontradoException("TIPO_BENEFICIO_NAO_ENCONTRADO", "Tipo de benefício não encontrado.");

    private static TipoBeneficioResponse ToResponse(TipoBeneficio t) =>
        new(t.Id, t.Codigo, t.Nome, t.Descricao, t.UnidadeValor, t.Ativo, t.CreatedAt, t.UpdatedAt);
}
