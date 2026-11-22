namespace RSIV.Domain.Campanhas;

public class CampanhaRegra : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid CampanhaId { get; set; }
    public Guid TipoRegraId { get; set; }
    public string? Descricao { get; set; }
    public decimal? Valor { get; set; }
    public int? Quantidade { get; set; }
    public string? Configuracao { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Campanha Campanha { get; set; } = null!;
    public TipoRegra TipoRegra { get; set; } = null!;
}
