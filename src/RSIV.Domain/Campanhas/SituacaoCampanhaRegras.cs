using System.Linq.Expressions;
using RSIV.Domain.Enums;

namespace RSIV.Domain.Campanhas;

// Regra única da situação derivada da campanha (B22), compartilhada pela
// listagem, pela validação de voucher e pela geração automática.
public static class SituacaoCampanhaRegras
{
    public static SituacaoCampanha Calcular(Campanha campanha, DateTime hoje)
    {
        if (campanha.DataPublicacao is null || campanha.Status == StatusCampanha.Inativa) return SituacaoCampanha.Inativa;
        if (hoje < campanha.DataInicio.Date) return SituacaoCampanha.Agendada;
        if (hoje > campanha.DataFim.Date) return SituacaoCampanha.Encerrada;
        return SituacaoCampanha.Ativa;
    }

    // Mesma regra de Calcular para SituacaoCampanha.Ativa, traduzível para SQL pelo EF.
    public static Expression<Func<Campanha, bool>> PredicadoAtiva(DateTime hoje) =>
        c => c.DataPublicacao != null && c.Status != StatusCampanha.Inativa && c.DataInicio.Date <= hoje && hoje <= c.DataFim.Date;
}
