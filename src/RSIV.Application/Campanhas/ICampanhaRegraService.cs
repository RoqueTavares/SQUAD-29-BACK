using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Application.Campanhas;

public interface ICampanhaRegraService
{
    Task<CampanhaRegraResponse> AdicionarAsync(Guid campanhaId, SalvarRegraRequest request);
    Task<CampanhaRegraResponse> AtualizarAsync(Guid campanhaId, Guid regraId, SalvarRegraRequest request);
    Task<IReadOnlyList<CampanhaRegraResponse>> ListarAsync(Guid campanhaId);
}
