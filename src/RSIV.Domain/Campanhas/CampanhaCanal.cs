using RSIV.Domain.Comum;

namespace RSIV.Domain.Campanhas;

public class CampanhaCanal : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid CampanhaId { get; set; }
    public Guid CanalId { get; set; }

    public Campanha Campanha { get; set; } = null!;
    public Canal Canal { get; set; } = null!;
}
