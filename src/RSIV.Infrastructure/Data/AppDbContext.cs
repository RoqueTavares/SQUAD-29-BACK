using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Entities;

namespace RSIV.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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
