using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.GruposLojas.DTOs;

namespace RSIV.Application.GruposLojas;

public interface IGrupoLojasService
{
    Task<GrupoLojasResponse> CriarAsync(CriarGrupoLojasRequest request);

    Task<PagedResult<GrupoLojasResponse>> ListarAsync(int page, int pageSize);

    Task<GrupoLojasResponse?> ObterPorIdAsync(Guid id);

    Task<GrupoLojasResponse?> AtualizarAsync(Guid id, AtualizarGrupoLojasRequest request);

    Task<bool> ExcluirAsync(Guid id);
}
