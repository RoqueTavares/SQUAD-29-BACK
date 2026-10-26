using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Application.Campanhas;

public interface ICampanhaService
{
    Task<CampanhaResponse> CriarAsync(CriarCampanhaRequest request);
    Task<PagedResult<CampanhaResponse>> ListarAsync(int page, int pageSize, string? status, string? situacao);
    Task<CampanhaResponse?> ObterPorIdAsync(Guid id);
    Task<CampanhaResponse?> AtualizarAsync(Guid id, AtualizarCampanhaRequest request);
    Task<CampanhaResponse?> AlterarStatusAsync(Guid id, AlterarStatusRequest request);
    Task<bool> ExcluirAsync(Guid id);
}
