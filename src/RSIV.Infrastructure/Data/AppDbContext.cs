using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Entities;

namespace RSIV.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Loja> Lojas => Set<Loja>();
    public DbSet<Canal> Canais => Set<Canal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Loja>(e =>
        {
            e.ToTable("Loja");
            e.HasKey(l => l.id);
            e.Property(l => l.id).HasColumnName("id");
            e.Property(l => l.nome).HasColumnName("nome").IsRequired();
            e.Property(l => l.grupo_lojas_id).HasColumnName("grupo_lojas_id").IsRequired();
            e.HasIndex(l => l.grupo_lojas_id);
        });

        modelBuilder.Entity<Canal>(e =>
        {
            e.ToTable("Canal");
            e.HasKey(c => c.id);
            e.Property(c => c.id).HasColumnName("id");
            e.Property(c => c.nome).HasColumnName("nome").IsRequired();
        });
    }
}
