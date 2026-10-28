using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Application.Campanhas;

public interface IRestricaoCampanhaService
{
    Task<RestricaoResponse> CriarAsync(Guid campanhaId, SalvarRestricaoRequest request);
    Task<RestricaoResponse> AtualizarAsync(Guid campanhaId, SalvarRestricaoRequest request);
    Task<RestricaoResponse> ObterAsync(Guid campanhaId);
}
