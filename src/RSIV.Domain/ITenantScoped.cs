namespace RSIV.Domain;

// Marca as entidades isoladas por tenant (multi-tenancy com banco único e coluna tenant_id).
// O AppDbContext aplica filtro global por tenant e preenche TenantId ao salvar.
// Catálogos globais (Tipo_Regra, Tipo_Beneficio, Campo_Parametro) NÃO implementam esta interface.
public interface ITenantScoped
{
    Guid TenantId { get; set; }
}
