using Microsoft.EntityFrameworkCore;
using RSIV.Application.CamposParametro;
using RSIV.Application.CamposParametro.DTOs;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CampoParametroService(AppDbContext db) : ICampoParametroService
{
    private static readonly HashSet<string> TiposDadoValidos =
        ["TEXTO", "NUMERO", "DATA", "BOOLEANO", "SELECT", "MULTISELECT"];
    private const int TamanhoMaximoPagina = 100;

    public async Task<CampoParametroResponse> CriarAsync(CriarCampoParametroRequest request)
    {
        ValidarTipoDado(request.TipoDado);
        await GarantirTipoRegraExistenteAsync(request.TipoRegraId);
        await GarantirChaveDisponivelAsync(request.TipoRegraId, request.Chave.Trim(), idIgnorado: null);

        var campo = new CampoParametro
        {
            Id = Guid.NewGuid(),
            TipoRegraId = request.TipoRegraId,
            Chave = request.Chave.Trim(),
            Rotulo = request.Rotulo.Trim(),
            TipoDado = request.TipoDado.Trim().ToUpperInvariant(),
            Obrigatorio = request.Obrigatorio,
            Opcoes = request.Opcoes,
            Ordem = request.Ordem,
            Ativo = request.Ativo
        };

        db.CamposParametro.Add(campo);
        await db.SaveChangesAsync();
        return ToResponse(campo);
    }

    public async Task<PagedResult<CampoParametroResponse>> ListarAsync(int page, int pageSize, Guid? tipoRegraId)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.CamposParametro.AsQueryable();
        if (tipoRegraId.HasValue)
            query = query.Where(c => c.TipoRegraId == tipoRegraId.Value);

        var total = await query.CountAsync();
        var campos = await query
            .OrderBy(c => c.Ordem ?? int.MaxValue)
            .ThenBy(c => c.Rotulo)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<CampoParametroResponse>(campos.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<CampoParametroResponse> ObterPorIdAsync(Guid id) => ToResponse(await BuscarAsync(id));

    public async Task<CampoParametroResponse> AtualizarAsync(Guid id, AtualizarCampoParametroRequest request)
    {
        var campo = await BuscarAsync(id);

        if (request.Rotulo is not null) campo.Rotulo = request.Rotulo.Trim();
        if (request.TipoDado is not null)
        {
            ValidarTipoDado(request.TipoDado);
            campo.TipoDado = request.TipoDado.Trim().ToUpperInvariant();
        }
        if (request.Obrigatorio.HasValue) campo.Obrigatorio = request.Obrigatorio.Value;
        if (request.Opcoes is not null) campo.Opcoes = request.Opcoes;
        if (request.Ordem.HasValue) campo.Ordem = request.Ordem.Value;
        if (request.Ativo.HasValue) campo.Ativo = request.Ativo.Value;

        await db.SaveChangesAsync();
        return ToResponse(campo);
    }

    public async Task ExcluirAsync(Guid id)
    {
        var campo = await BuscarAsync(id);
        db.CamposParametro.Remove(campo);
        await db.SaveChangesAsync();
    }

    private static void ValidarTipoDado(string tipoDado)
    {
        if (!TiposDadoValidos.Contains(tipoDado.Trim().ToUpperInvariant()))
            throw new ValidacaoException("CAMPO_INVALIDO",
                $"tipoDado deve ser um dos valores: {string.Join(", ", TiposDadoValidos)}.", "tipoDado");
    }

    private async Task GarantirTipoRegraExistenteAsync(Guid tipoRegraId)
    {
        var existe = await db.TiposRegra.AnyAsync(t => t.Id == tipoRegraId);
        if (!existe)
            throw new NaoEncontradoException("TIPO_REGRA_NAO_ENCONTRADO", "Tipo de regra não encontrado.");
    }

    private async Task GarantirChaveDisponivelAsync(Guid tipoRegraId, string chave, Guid? idIgnorado)
    {
        var emUso = await db.CamposParametro.AnyAsync(c =>
            c.TipoRegraId == tipoRegraId && c.Chave == chave && c.Id != idIgnorado);
        if (emUso)
            throw new ConflitoException("CHAVE_JA_CADASTRADA",
                "Já existe um campo com esta chave para o tipo de regra informado.", "chave");
    }

    private async Task<CampoParametro> BuscarAsync(Guid id) =>
        await db.CamposParametro.FindAsync(id)
        ?? throw new NaoEncontradoException("CAMPO_PARAMETRO_NAO_ENCONTRADO", "Campo parâmetro não encontrado.");

    private static CampoParametroResponse ToResponse(CampoParametro c) =>
        new(c.Id, c.TipoRegraId, c.Chave, c.Rotulo, c.TipoDado, c.Obrigatorio, c.Opcoes, c.Ordem, c.Ativo);
}
