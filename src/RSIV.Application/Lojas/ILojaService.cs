using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Lojas.DTOs;

namespace RSIV.Application.Lojas;

public interface ILojaService
{
    Task<LojaResponse> CriarAsync(CriarLojaRequest request);
    Task<PagedResult<LojaResponse>> ListarAsync(int page, int pageSize, Guid? grupoId);
    Task<LojaResponse?> ObterPorIdAsync(Guid id);
    Task<LojaResponse?> AtualizarAsync(Guid id, AtualizarLojaRequest request);
    Task<bool> ExcluirAsync(Guid id);
}
