using RSIV.Domain.Vendas;

namespace RSIV.Domain.Campanhas.Avaliadores;

// ITEM_ESPECIFICO: a compra deve conter pelo menos um dos produtos configurados.
public class AvaliadorItemEspecifico : IAvaliadorRegra
{
    public string TipoRegra => TipoRegraCodigo.ItemEspecifico;

    public bool Avalia(CampanhaRegra regra, ContextoTransacao contexto)
    {
        var exigidos = ConfiguracaoRegra.LerProdutoIds(regra.Configuracao).ToHashSet();
        return exigidos.Count > 0 && contexto.Itens.Any(i => exigidos.Contains(i.ProdutoId));
    }
}
