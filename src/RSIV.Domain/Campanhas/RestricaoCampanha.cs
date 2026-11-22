namespace RSIV.Domain.Campanhas;

public class RestricaoCampanha : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid CampanhaId { get; set; }
    public decimal? ValorMinimo { get; set; }
    public int? LimiteUsoCliente { get; set; }
    public DateTime? DataInicioValidade { get; set; }
    public DateTime? DataFimValidade { get; set; }

    public Campanha Campanha { get; set; } = null!;
}
