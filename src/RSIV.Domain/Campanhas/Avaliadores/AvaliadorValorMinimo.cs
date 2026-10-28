using RSIV.Domain.Vendas;

namespace RSIV.Domain.Campanhas.Avaliadores;

// VALOR_MINIMO: o valor total da compra deve atingir o mínimo configurado.
public class AvaliadorValorMinimo : IAvaliadorRegra
{
    public string TipoRegra => TipoRegraCodigo.ValorMinimo;

    public bool Avalia(CampanhaRegra regra, ContextoTransacao contexto)
        => regra.Valor is { } minimo && contexto.ValorTotal >= minimo;
}
