using RSIV.Domain.Vendas;

namespace RSIV.Domain.Campanhas.Avaliadores;

// CATEGORIA: a compra deve conter pelo menos um item de uma das categorias
// configuradas.
public class AvaliadorCategoria : IAvaliadorRegra
{
    public string TipoRegra => TipoRegraCodigo.Categoria;

    public bool Avalia(CampanhaRegra regra, ContextoTransacao contexto)
    {
        var exigidas = ConfiguracaoRegra.LerCategoriaIds(regra.Configuracao).ToHashSet();
        return exigidas.Count > 0
            && contexto.Itens.Any(i => i.CategoriaId is { } categoria && exigidas.Contains(categoria));
    }
}
