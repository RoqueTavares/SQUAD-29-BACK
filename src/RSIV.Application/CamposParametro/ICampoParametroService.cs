using RSIV.Application.CamposParametro.DTOs;
using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Application.CamposParametro;

public interface ICampoParametroService
{
    Task<CampoParametroResponse> CriarAsync(CriarCampoParametroRequest request);
    Task<PagedResult<CampoParametroResponse>> ListarAsync(int page, int pageSize, Guid? tipoRegraId);
    Task<CampoParametroResponse> ObterPorIdAsync(Guid id);
    Task<CampoParametroResponse> AtualizarAsync(Guid id, AtualizarCampoParametroRequest request);
    Task ExcluirAsync(Guid id);
}
