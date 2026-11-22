using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RSIV.Domain;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data.Configurations.Comum;

namespace RSIV.Infrastructure.Data;

// Multi-tenant com banco único: toda entidade ITenantScoped tem tenant_id, filtro global por tenant
// e preenchimento automático ao salvar. Ver docs/adr/0001-multi-tenancy.md.
public class AppDbContext : DbContext
{
    private readonly ITenantContext? _tenant;

    // O tenant vem do DI (requisição/worker). Sem ITenantContext (testes unitários que montam o contexto
    // à mão) não há isolamento; em produção o DI sempre fornece um.
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext? tenant = null) : base(options)
    {
        _tenant = tenant;
    }

    // Lidos pelos filtros globais; o EF os parametriza por instância do contexto.
    private bool SemIsolamento => _tenant is null || _tenant.Sistema;
    private Guid? TenantAtual => _tenant?.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Canal> Canais => Set<Canal>();
    public DbSet<TipoBeneficio> TiposBeneficio => Set<TipoBeneficio>();
    public DbSet<TipoRegra> TiposRegra => Set<TipoRegra>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<PerfilAcesso> PerfisAcesso => Set<PerfilAcesso>();
    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<GrupoLojas> GruposLojas => Set<GrupoLojas>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ChaveApi> ChavesApi => Set<ChaveApi>();
    public DbSet<CampoParametro> CamposParametro => Set<CampoParametro>();
    public DbSet<Campanha> Campanhas => Set<Campanha>();
    public DbSet<CampanhaLoja> CampanhasLojas => Set<CampanhaLoja>();
    public DbSet<CampanhaCanal> CampanhasCanais => Set<CampanhaCanal>();
    public DbSet<CampanhaRegra> CampanhasRegras => Set<CampanhaRegra>();
    public DbSet<RestricaoCampanha> RestricoesCampanha => Set<RestricaoCampanha>();
    public DbSet<SolicitacaoPublicacao> SolicitacoesPublicacao => Set<SolicitacaoPublicacao>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<VoucherHistorico> VouchersHistorico => Set<VoucherHistorico>();
    public DbSet<TransacaoCompra> TransacoesCompra => Set<TransacaoCompra>();
    public DbSet<TransacaoItem> TransacoesItens => Set<TransacaoItem>();
    public DbSet<JobGeracaoVoucher> JobsGeracaoVoucher => Set<JobGeracaoVoucher>();
    public DbSet<LogOperacao> LogsOperacao => Set<LogOperacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        var configurar = typeof(AppDbContext).GetMethod(nameof(ConfigurarTenant), BindingFlags.Instance | BindingFlags.NonPublic)!;
        foreach (var tipo in modelBuilder.Model.GetEntityTypes()
                     .Select(e => e.ClrType)
                     .Where(t => typeof(ITenantScoped).IsAssignableFrom(t))
                     .ToList())
        {
            configurar.MakeGenericMethod(tipo).Invoke(this, [modelBuilder]);
        }
    }

    // Coluna tenant_id (obrigatória, indexada, FK para Tenant) e filtro global. Nunca há cascade a partir de Tenant.
    private void ConfigurarTenant<T>(ModelBuilder modelBuilder) where T : class, ITenantScoped
    {
        var entidade = modelBuilder.Entity<T>();
        var tabela = modelBuilder.Model.FindEntityType(typeof(T))!.GetTableName()!.ToLowerInvariant();

        entidade.Property(e => e.TenantId).HasColumnName("tenant_id").HasColumnType("uuid").IsRequired();
        entidade.HasIndex(e => e.TenantId).HasDatabaseName($"ix_{tabela}_tenant_id");
        entidade.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(e => e.TenantId)
            .HasConstraintName($"fk_{tabela}_tenant_tenant_id")
            .OnDelete(DeleteBehavior.Restrict);

        // TenantAtual nulo (sem tenant e fora do modo sistema) não casa com nenhuma linha: falha fechada.
        entidade.HasQueryFilter(e => SemIsolamento || e.TenantId == TenantAtual);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AplicarTenant();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AplicarTenant();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // Carimba o tenant nas linhas novas e impede gravar em outro tenant ou mover uma linha entre tenants.
    private void AplicarTenant()
    {
        foreach (var entrada in ChangeTracker.Entries<ITenantScoped>())
        {
            if (entrada.State == EntityState.Added)
            {
                if (entrada.Entity.TenantId == Guid.Empty)
                {
                    if (_tenant?.TenantId is { } tenantId)
                        entrada.Entity.TenantId = tenantId;
                    else if (_tenant is not null)
                        throw new InvalidOperationException(
                            $"Nenhum tenant definido para gravar {entrada.Metadata.ClrType.Name}. " +
                            "Operações em modo sistema precisam informar TenantId explicitamente.");
                }
                else if (_tenant?.TenantId is { } atual && entrada.Entity.TenantId != atual)
                {
                    throw new InvalidOperationException(
                        $"Tentativa de gravar {entrada.Metadata.ClrType.Name} em outro tenant.");
                }
            }
            else if (entrada.State == EntityState.Modified && entrada.Property(e => e.TenantId).IsModified)
            {
                throw new InvalidOperationException(
                    $"O tenant de {entrada.Metadata.ClrType.Name} não pode ser alterado.");
            }
        }
    }
}
