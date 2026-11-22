using RSIV.Domain.Comum;

namespace RSIV.Domain.Campanhas;

public class CampanhaLoja : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid CampanhaId { get; set; }
    public Guid LojaId { get; set; }

    public Campanha Campanha { get; set; } = null!;
    public Loja Loja { get; set; } = null!;
}
