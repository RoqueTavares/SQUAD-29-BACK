using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Application.Solicitacoes;
using RSIV.Application.Solicitacoes.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class SolicitacaoDecisaoService(AppDbContext db, ICampanhaPublicacaoValidator validador) : ISolicitacaoDecisaoService
{
    public async Task AprovarAsync(Guid solicitacaoId, Guid gestorId)
    {
        var solicitacao = await CarregarAguardandoAnaliseAsync(solicitacaoId);
        GarantirSegregacao(solicitacao, gestorId);

        var pendencias = await validador.ValidarAsync(solicitacao.CampanhaId);
        if (pendencias.Count > 0)
            throw new ValidacaoException(pendencias);

        var agora = DateTime.UtcNow;
        var campanha = solicitacao.Campanha;

        solicitacao.Status = StatusCampanha.Aprovada;
        solicitacao.AnalistaId = gestorId;
        solicitacao.DataAnalise = agora;

        campanha.Status = StatusCampanha.Aprovada;
        campanha.GestorId = gestorId;
        campanha.DataDecisao = agora;
        campanha.DataPublicacao = agora;
        campanha.UpdatedAt = agora;

        await db.SaveChangesAsync();
    }

    public async Task RejeitarAsync(Guid solicitacaoId, Guid gestorId, RejeitarSolicitacaoRequest request)
    {
        var justificativa = request.Justificativa?.Trim();
        if (string.IsNullOrEmpty(justificativa))
            throw new ValidacaoException("JUSTIFICATIVA_OBRIGATORIA", "Informe a justificativa da rejeição.", "justificativa");

        var solicitacao = await CarregarAguardandoAnaliseAsync(solicitacaoId);
        GarantirSegregacao(solicitacao, gestorId);
        var agora = DateTime.UtcNow;
        var campanha = solicitacao.Campanha;

        solicitacao.Status = StatusCampanha.Rejeitada;
        solicitacao.AnalistaId = gestorId;
        solicitacao.DataAnalise = agora;
        solicitacao.Observacao = justificativa;

        campanha.Status = StatusCampanha.Rejeitada;
        campanha.GestorId = gestorId;
        campanha.DataDecisao = agora;
        campanha.JustificativaRejeicao = justificativa;
        campanha.UpdatedAt = agora;

        await db.SaveChangesAsync();
    }

    // Segregação de funções: quem enviou a campanha para análise não pode decidir sobre ela.
    private static void GarantirSegregacao(SolicitacaoPublicacao solicitacao, Guid analistaId)
    {
        if (solicitacao.SolicitanteId == analistaId)
            throw new AcessoNegadoException("AUTOAPROVACAO_NAO_PERMITIDA",
                "A solicitação deve ser decidida por um usuário diferente de quem a enviou.");
    }

    private async Task<SolicitacaoPublicacao> CarregarAguardandoAnaliseAsync(Guid solicitacaoId)
    {
        var solicitacao = await db.SolicitacoesPublicacao
            .Include(s => s.Campanha)
            .FirstOrDefaultAsync(s => s.Id == solicitacaoId)
            ?? throw new NaoEncontradoException("SOLICITACAO_NAO_ENCONTRADA", "Solicitação não encontrada.");

        if (solicitacao.Status != StatusCampanha.AguardandoAnalise)
            throw new ConflitoException("SOLICITACAO_JA_DECIDIDA",
                $"Solicitação com status '{solicitacao.Status}' não pode ser decidida.");

        return solicitacao;
    }
}
