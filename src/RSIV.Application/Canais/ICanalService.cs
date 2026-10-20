using RSIV.Application.Canais.DTOs;
using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Application.Canais;

public interface ICanalService
{
    Task<CanalResponse> CriarAsync(CriarCanalRequest request);
    Task<PagedResult<CanalResponse>> ListarAsync(int page, int pageSize);
    Task<CanalResponse> ObterPorIdAsync(Guid id);
    Task<CanalResponse> AtualizarAsync(Guid id, AtualizarCanalRequest request);
    Task ExcluirAsync(Guid id);
}
