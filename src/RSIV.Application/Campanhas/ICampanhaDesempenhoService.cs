using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Application.Campanhas;

public interface ICampanhaDesempenhoService
{
    Task<DesempenhoCampanhaResponse> ObterDesempenhoAsync(Guid campanhaId, CancellationToken ct = default);

    Task<DesempenhoResumoResponse> ObterResumoAsync(DateTime? de, DateTime? ate, CancellationToken ct = default);
}
