namespace RSIV.Domain;

// Tenant da operação corrente (requisição HTTP, job de background ou seed).
//  - TenantId definido: consultas e gravações ficam restritas a esse tenant.
//  - Sistema: operação interna que atravessa tenants (workers, login, resolução de chave de API).
//  - Nenhum dos dois: falha fechada — consultas não retornam nada e gravações são rejeitadas.
public interface ITenantContext
{
    Guid? TenantId { get; }
    bool Sistema { get; }

    void Definir(Guid tenantId);
    void UsarSistema();
}
