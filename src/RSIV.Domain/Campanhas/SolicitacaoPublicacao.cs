using RSIV.Domain.Comum;

namespace RSIV.Domain.Campanhas;

public class SolicitacaoPublicacao : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid CampanhaId { get; set; }
    public Guid SolicitanteId { get; set; }
    public Guid? AnalistaId { get; set; }
    public string Status { get; set; } = null!;
    public DateTime DataSolicitacao { get; set; }
    public DateTime? DataAnalise { get; set; }
    public string? Observacao { get; set; }

    public Campanha Campanha { get; set; } = null!;
    public Usuario Solicitante { get; set; } = null!;
    public Usuario? Analista { get; set; }
}
