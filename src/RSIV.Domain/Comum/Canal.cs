using RSIV.Domain.Campanhas;
using RSIV.Domain.Vendas;

namespace RSIV.Domain.Comum;

public class Canal : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<CampanhaCanal> Campanhas { get; set; } = new List<CampanhaCanal>();
    public ICollection<TransacaoCompra> Transacoes { get; set; } = new List<TransacaoCompra>();
}
