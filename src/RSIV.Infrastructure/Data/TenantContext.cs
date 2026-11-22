using RSIV.Domain;

namespace RSIV.Infrastructure.Data;

// Registrado como Scoped: cada requisição / escopo de worker tem o seu próprio tenant.
public class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public bool Sistema { get; private set; }

    public void Definir(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant inválido.", nameof(tenantId));

        TenantId = tenantId;
        Sistema = false;
    }

    public void UsarSistema()
    {
        TenantId = null;
        Sistema = true;
    }
}
