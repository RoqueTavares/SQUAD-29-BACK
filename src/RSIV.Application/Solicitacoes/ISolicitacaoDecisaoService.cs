using RSIV.Application.Solicitacoes.DTOs;

namespace RSIV.Application.Solicitacoes;

public interface ISolicitacaoDecisaoService
{
    Task AprovarAsync(Guid solicitacaoId, Guid gestorId);
    Task RejeitarAsync(Guid solicitacaoId, Guid gestorId, RejeitarSolicitacaoRequest request);
}
