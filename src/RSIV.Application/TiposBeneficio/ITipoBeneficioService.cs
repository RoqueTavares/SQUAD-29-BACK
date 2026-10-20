using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.TiposBeneficio.DTOs;

namespace RSIV.Application.TiposBeneficio;

public interface ITipoBeneficioService
{
    Task<TipoBeneficioResponse> CriarAsync(CriarTipoBeneficioRequest request);
    Task<PagedResult<TipoBeneficioResponse>> ListarAsync(int page, int pageSize, bool? ativo);
    Task<TipoBeneficioResponse> ObterPorIdAsync(Guid id);
    Task<TipoBeneficioResponse> AtualizarAsync(Guid id, AtualizarTipoBeneficioRequest request);
    Task ExcluirAsync(Guid id);
}
