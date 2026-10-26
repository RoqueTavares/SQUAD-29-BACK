using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Solicitacoes.DTOs;

namespace RSIV.Application.Solicitacoes;

public interface ISolicitacaoConsultaService
{
    Task<PagedResult<SolicitacaoListaItemResponse>> ListarAsync(
        int page,
        int pageSize,
        string? status,
        bool gestorVeTodas,
        Guid usuarioId);

    Task<SolicitacaoDetalheResponse> ObterPorIdAsync(Guid id, bool gestorVeTodas, Guid usuarioId);
}
