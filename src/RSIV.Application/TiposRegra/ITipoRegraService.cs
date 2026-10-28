using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.TiposRegra.DTOs;

namespace RSIV.Application.TiposRegra;

public interface ITipoRegraService
{
    Task<TipoRegraResponse> CriarAsync(CriarTipoRegraRequest request);
    Task<PagedResult<TipoRegraResponse>> ListarAsync(int page, int pageSize, bool? ativo);
    Task<TipoRegraResponse> ObterPorIdAsync(Guid id);
    Task<TipoRegraResponse> AtualizarAsync(Guid id, AtualizarTipoRegraRequest request);
    Task ExcluirAsync(Guid id);
}
