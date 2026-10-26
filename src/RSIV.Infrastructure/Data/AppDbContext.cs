using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data.Configurations.Comum;
using Cliente = RSIV.Domain.Entities.Cliente;

namespace RSIV.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Canal> Canais => Set<Canal>();
    public DbSet<TipoBeneficio> TiposBeneficio => Set<TipoBeneficio>();
    public DbSet<TipoRegra> TiposRegra => Set<TipoRegra>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<GrupoLojas> GruposLojas => Set<GrupoLojas>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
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
    public DbSet<LogOperacao> LogsOperacao => Set<LogOperacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("Cliente");
            e.HasKey(c => c.id);
            e.Property(c => c.id).HasColumnName("id");
            e.Property(c => c.cpf).HasColumnName("cpf").HasMaxLength(11).IsRequired();
            e.Property(c => c.nome).HasColumnName("nome").IsRequired();
            e.Property(c => c.created_at).HasColumnName("created_at").IsRequired();
            e.Property(c => c.updated_at).HasColumnName("updated_at").IsRequired();
            e.HasIndex(c => c.cpf).IsUnique();
        });
    }
}
