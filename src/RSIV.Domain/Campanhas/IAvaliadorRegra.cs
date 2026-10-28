using RSIV.Domain.Vendas;

namespace RSIV.Domain.Campanhas;

// Avalia um tipo específico de regra contra o contexto de uma transação.
// Para acrescentar um novo tipo de regra, basta implementar esta interface
// e registrá-la no contêiner de DI — o MotorDeRegras passa a usá-la sozinho.
public interface IAvaliadorRegra
{
    // Código do Tipo_Regra que este avaliador atende (ver TipoRegraCodigo).
    string TipoRegra { get; }

    bool Avalia(CampanhaRegra regra, ContextoTransacao contexto);
}
