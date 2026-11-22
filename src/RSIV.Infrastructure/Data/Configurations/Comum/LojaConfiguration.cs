using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Comum;

namespace RSIV.Infrastructure.Data.Configurations.Comum;

public class LojaConfiguration : IEntityTypeConfiguration<Loja>
{
    public void Configure(EntityTypeBuilder<Loja> builder)
    {
        builder.ToTable("Loja");

        builder.HasKey(x => x.Id).HasName("pk_loja");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.GrupoId).HasColumnName("grupo_id").HasColumnType("uuid");
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Cnpj).HasColumnName("cnpj").HasMaxLength(18);
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => new { x.TenantId, x.Cnpj }).IsUnique().HasDatabaseName("ux_loja_cnpj");
        builder.HasIndex(x => x.GrupoId).HasDatabaseName("ix_loja_grupo_id");

        builder.HasOne(x => x.Grupo)
            .WithMany(x => x.Lojas)
            .HasForeignKey(x => x.GrupoId)
            .HasConstraintName("fk_loja_grupo_lojas_grupo_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
