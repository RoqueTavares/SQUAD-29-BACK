using RSIV.Domain.Campanhas;
using RSIV.Domain.Vendas;

namespace RSIV.Domain.Comum;

public class Loja : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid GrupoId { get; set; }
    public string Nome { get; set; } = null!;
    public string? Cnpj { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public GrupoLojas Grupo { get; set; } = null!;
    public ICollection<CampanhaLoja> Campanhas { get; set; } = new List<CampanhaLoja>();
    public ICollection<TransacaoCompra> Transacoes { get; set; } = new List<TransacaoCompra>();
}
