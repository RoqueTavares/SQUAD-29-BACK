using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CampanhaRegraService(AppDbContext db) : ICampanhaRegraService
{
    public async Task<CampanhaRegraResponse> AdicionarAsync(Guid campanhaId, SalvarRegraRequest request)
    {
        await ObterCampanhaEditavelAsync(campanhaId);
        var tipo = await ResolverTipoRegraAsync(request.Tipo);
        Validar(request);

        var regra = new CampanhaRegra
        {
            Id = Guid.NewGuid(),
            CampanhaId = campanhaId,
            TipoRegraId = tipo.Id,
            Descricao = request.Descricao,
            Valor = request.Tipo == TipoRegraCodigo.ValorMinimo ? request.Valor : null,
            Configuracao = MontarConfiguracao(request),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.CampanhasRegras.Add(regra);
        await db.SaveChangesAsync();

        return ToResponse(regra, tipo.Codigo);
    }

    public async Task<CampanhaRegraResponse> AtualizarAsync(Guid campanhaId, Guid regraId, SalvarRegraRequest request)
    {
        await ObterCampanhaEditavelAsync(campanhaId);

        var regra = await db.CampanhasRegras
            .SingleOrDefaultAsync(r => r.Id == regraId && r.CampanhaId == campanhaId)
            ?? throw new NaoEncontradoException("REGRA_NAO_ENCONTRADA", "Regra não encontrada.");

        var tipo = await ResolverTipoRegraAsync(request.Tipo);
        Validar(request);

        regra.TipoRegraId = tipo.Id;
        regra.Descricao = request.Descricao;
        regra.Valor = request.Tipo == TipoRegraCodigo.ValorMinimo ? request.Valor : null;
        regra.Configuracao = MontarConfiguracao(request);
        regra.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ToResponse(regra, tipo.Codigo);
    }

    public async Task<IReadOnlyList<CampanhaRegraResponse>> ListarAsync(Guid campanhaId)
    {
        await ObterCampanhaAsync(campanhaId);

        var regras = await db.CampanhasRegras
            .AsNoTracking()
            .Include(r => r.TipoRegra)
            .Where(r => r.CampanhaId == campanhaId)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();

        return regras.Select(r => ToResponse(r, r.TipoRegra.Codigo)).ToList();
    }

    // Validação dos parâmetros específicos de cada tipo de regra.
    private static void Validar(SalvarRegraRequest request)
    {
        var erros = new List<ErroDetalhe>();

        switch (request.Tipo)
        {
            case TipoRegraCodigo.ValorMinimo:
                if (request.Valor is not > 0)
                    erros.Add(new ErroDetalhe("valor", "VALOR_INVALIDO", "O valor deve ser maior que zero."));
                break;

            case TipoRegraCodigo.ItemEspecifico:
                if (ListaVazia(request.ProdutoIds))
                    erros.Add(new ErroDetalhe("produtoIds", "PRODUTOS_OBRIGATORIOS", "Informe ao menos um id de produto."));
                break;

            case TipoRegraCodigo.Categoria:
                if (ListaVazia(request.CategoriaIds))
                    erros.Add(new ErroDetalhe("categoriaIds", "CATEGORIAS_OBRIGATORIAS", "Informe ao menos um id de categoria."));
                break;
        }

        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    private async Task<TipoRegra> ResolverTipoRegraAsync(string codigo)
    {
        if (!TipoRegraCodigo.Todos.Contains(codigo))
            throw new ValidacaoException(
                "TIPO_REGRA_INVALIDO",
                $"Tipo de regra inválido. Esperado um de: {string.Join(", ", TipoRegraCodigo.Todos)}.",
                "tipo");

        return await db.TiposRegra.SingleOrDefaultAsync(t => t.Codigo == codigo)
            ?? throw new ValidacaoException(
                "TIPO_REGRA_NAO_CADASTRADO",
                $"O tipo de regra '{codigo}' não está cadastrado no catálogo.",
                "tipo");
    }

    private static string? MontarConfiguracao(SalvarRegraRequest request) => request.Tipo switch
    {
        TipoRegraCodigo.ItemEspecifico => ConfiguracaoRegra.SerializarProdutoIds(request.ProdutoIds!),
        TipoRegraCodigo.Categoria => ConfiguracaoRegra.SerializarCategoriaIds(request.CategoriaIds!),
        _ => null
    };

    private async Task<Campanha> ObterCampanhaEditavelAsync(Guid campanhaId)
    {
        var campanha = await ObterCampanhaAsync(campanhaId);

        if (campanha.DataPublicacao is not null ||
            campanha.Status == StatusCampanha.Ativa ||
            campanha.Status == StatusCampanha.Inativa)
            throw new ConflitoException(
                "REGRA_NAO_EDITAVEL",
                "As regras só podem ser editadas antes da publicação da campanha.");

        return campanha;
    }

    private async Task<Campanha> ObterCampanhaAsync(Guid campanhaId) =>
        await db.Campanhas.FindAsync(campanhaId)
        ?? throw new NaoEncontradoException("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada.");

    private static bool ListaVazia(List<Guid>? lista) => lista is null || lista.Count == 0;

    private static CampanhaRegraResponse ToResponse(CampanhaRegra regra, string codigoTipo) =>
        new(
            regra.Id,
            regra.CampanhaId,
            codigoTipo,
            regra.Descricao,
            regra.Valor,
            ConfiguracaoRegra.LerProdutoIds(regra.Configuracao).ToList(),
            ConfiguracaoRegra.LerCategoriaIds(regra.Configuracao).ToList(),
            regra.CreatedAt,
            regra.UpdatedAt ?? regra.CreatedAt);
}
