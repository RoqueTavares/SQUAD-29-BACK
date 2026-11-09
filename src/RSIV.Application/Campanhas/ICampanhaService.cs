using RSIV.Application.Campanhas.DTOs;

namespace RSIV.Application.Campanhas;

public interface ICampanhaService
{
    // solicitanteId: usuário que criou a campanha; quando informado, abre a Solicitacao_Publicacao para análise.
    Task<CampanhaResponse> CriarAsync(CriarCampanhaRequest request, Guid? solicitanteId = null);
    Task<PagedResult<CampanhaResponse>> ListarAsync(int page, int pageSize, string? status, string? situacao);
    Task<CampanhaResponse?> ObterPorIdAsync(Guid id);
    Task<CampanhaResponse?> AtualizarAsync(Guid id, AtualizarCampanhaRequest request);
    Task<bool> ExcluirAsync(Guid id);

    // Aprovada/Ativa → Inativa. Vouchers já emitidos seguem as regras atuais de validade; nenhum novo é gerado.
    Task<CampanhaResponse?> InativarAsync(Guid id);

    // Inativa → Aprovada (a situação Agendada/Ativa continua derivada das datas). Só enquanto o período não terminou.
    Task<CampanhaResponse?> ReativarAsync(Guid id);

    // Rejeitada → Aguardando análise, com nova Solicitacao_Publicacao. Revalida as pendências de publicação.
    Task<CampanhaResponse?> ReenviarAsync(Guid id, Guid solicitanteId);
}
