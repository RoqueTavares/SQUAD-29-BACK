using RSIV.Domain.Vendas;

namespace RSIV.Domain.Campanhas;

// Carrega as regras de uma campanha, avalia o contexto da transação e devolve
// se a compra é elegível. Cada regra é despachada para o avaliador do seu tipo;
// todas as regras precisam ser satisfeitas (uma campanha sem regras é elegível).
public class MotorDeRegras
{
    private readonly IReadOnlyDictionary<string, IAvaliadorRegra> _avaliadores;

    public MotorDeRegras(IEnumerable<IAvaliadorRegra> avaliadores)
        => _avaliadores = avaliadores.ToDictionary(a => a.TipoRegra);

    public bool Avaliar(Campanha campanha, ContextoTransacao contexto)
        => Avaliar(campanha.Regras, contexto);

    public bool Avaliar(IEnumerable<CampanhaRegra> regras, ContextoTransacao contexto)
    {
        foreach (var regra in regras)
        {
            var codigo = regra.TipoRegra?.Codigo
                ?? throw new InvalidOperationException(
                    "A regra não tem o Tipo_Regra carregado para avaliação.");

            if (!_avaliadores.TryGetValue(codigo, out var avaliador))
                throw new InvalidOperationException(
                    $"Nenhum avaliador registrado para o tipo de regra '{codigo}'.");

            if (!avaliador.Avalia(regra, contexto))
                return false;
        }

        return true;
    }
}
