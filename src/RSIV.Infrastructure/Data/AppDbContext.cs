using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Entities;

namespace RSIV.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<GrupoLojas> GruposLojas => Set<GrupoLojas>();
    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<Canal> Canais => Set<Canal>();
    public DbSet<TipoBeneficio> TiposBeneficio => Set<TipoBeneficio>();
    public DbSet<Campanha> Campanhas => Set<Campanha>();
    public DbSet<CampanhaLoja> CampanhaLojas => Set<CampanhaLoja>();
    public DbSet<CampanhaCanal> CampanhaCanais => Set<CampanhaCanal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("Usuario");
            e.HasKey(u => u.id);
            e.Property(u => u.id).HasColumnName("id");
            e.Property(u => u.nome).HasColumnName("nome").IsRequired();
            e.Property(u => u.email).HasColumnName("email").IsRequired();
            e.Property(u => u.senha_hash).HasColumnName("senha_hash").IsRequired();
            e.Property(u => u.perfil).HasColumnName("perfil").HasConversion<string>().IsRequired();
            e.Property(u => u.grupo_id).HasColumnName("grupo_id");
            e.Property(u => u.created_at).HasColumnName("created_at").IsRequired();
            e.Property(u => u.updated_at).HasColumnName("updated_at").IsRequired();
            e.HasIndex(u => u.email).IsUnique();
        });

        modelBuilder.Entity<GrupoLojas>(e =>
        {
            e.ToTable("Grupo_Lojas");
            e.HasKey(g => g.id);
            e.Property(g => g.id).HasColumnName("id");
            e.Property(g => g.nome).HasColumnName("nome").IsRequired();
        });

        modelBuilder.Entity<Loja>(e =>
        {
            e.ToTable("Loja");
            e.HasKey(l => l.id);
            e.Property(l => l.id).HasColumnName("id");
            e.Property(l => l.nome).HasColumnName("nome").IsRequired();
            e.Property(l => l.grupo_lojas_id).HasColumnName("grupo_lojas_id").IsRequired();
            e.HasOne(l => l.GrupoLojas)
             .WithMany(g => g.Lojas)
             .HasForeignKey(l => l.grupo_lojas_id)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(l => l.grupo_lojas_id);
        });

        modelBuilder.Entity<Canal>(e =>
        {
            e.ToTable("Canal");
            e.HasKey(c => c.id);
            e.Property(c => c.id).HasColumnName("id");
            e.Property(c => c.nome).HasColumnName("nome").IsRequired();
        });

        modelBuilder.Entity<TipoBeneficio>(e =>
        {
            e.ToTable("Tipo_Beneficio");
            e.HasKey(t => t.id);
            e.Property(t => t.id).HasColumnName("id");
            e.Property(t => t.nome).HasColumnName("nome").IsRequired();
        });

        modelBuilder.Entity<Campanha>(e =>
        {
            e.ToTable("Campanha");
            e.HasKey(c => c.id);
            e.Property(c => c.id).HasColumnName("id");
            e.Property(c => c.nome).HasColumnName("nome").IsRequired();
            e.Property(c => c.data_inicio).HasColumnName("data_inicio").IsRequired();
            e.Property(c => c.data_fim).HasColumnName("data_fim").IsRequired();
            e.Property(c => c.status).HasColumnName("status").IsRequired();
            e.Property(c => c.grupo_lojas_id).HasColumnName("grupo_lojas_id").IsRequired();
            e.Property(c => c.tipo_beneficio_id).HasColumnName("tipo_beneficio_id").IsRequired();
            e.Property(c => c.created_at).HasColumnName("created_at").IsRequired();
            e.Property(c => c.updated_at).HasColumnName("updated_at").IsRequired();
            e.HasOne(c => c.GrupoLojas)
             .WithMany(g => g.Campanhas)
             .HasForeignKey(c => c.grupo_lojas_id)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.TipoBeneficio)
             .WithMany(t => t.Campanhas)
             .HasForeignKey(c => c.tipo_beneficio_id)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(c => c.status);
            e.HasIndex(c => c.grupo_lojas_id);
        });

        modelBuilder.Entity<CampanhaLoja>(e =>
        {
            e.ToTable("Campanha_Loja");
            e.HasKey(cl => new { cl.campanha_id, cl.loja_id });
            e.Property(cl => cl.campanha_id).HasColumnName("campanha_id");
            e.Property(cl => cl.loja_id).HasColumnName("loja_id");
            e.HasOne(cl => cl.Campanha)
             .WithMany(c => c.CampanhaLojas)
             .HasForeignKey(cl => cl.campanha_id)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(cl => cl.Loja)
             .WithMany(l => l.CampanhaLojas)
             .HasForeignKey(cl => cl.loja_id)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(cl => cl.campanha_id);
        });

        modelBuilder.Entity<CampanhaCanal>(e =>
        {
            e.ToTable("Campanha_Canal");
            e.HasKey(cc => new { cc.campanha_id, cc.canal_id });
            e.Property(cc => cc.campanha_id).HasColumnName("campanha_id");
            e.Property(cc => cc.canal_id).HasColumnName("canal_id");
            e.HasOne(cc => cc.Campanha)
             .WithMany(c => c.CampanhaCanais)
             .HasForeignKey(cc => cc.campanha_id)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(cc => cc.Canal)
             .WithMany(c => c.CampanhaCanais)
             .HasForeignKey(cc => cc.canal_id)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(cc => cc.campanha_id);
        });
    }
}
