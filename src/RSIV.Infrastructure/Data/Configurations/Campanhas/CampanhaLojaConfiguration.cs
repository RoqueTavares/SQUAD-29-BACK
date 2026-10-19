using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class CampanhaLojaConfiguration : IEntityTypeConfiguration<CampanhaLoja>
{
    public void Configure(EntityTypeBuilder<CampanhaLoja> builder)
    {
        builder.ToTable("Campanha_Loja");

        builder.HasKey(x => new { x.CampanhaId, x.LojaId }).HasName("pk_campanha_loja");

        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id").HasColumnType("uuid");
        builder.Property(x => x.LojaId).HasColumnName("loja_id").HasColumnType("uuid");

        builder.HasIndex(x => x.LojaId).HasDatabaseName("ix_campanha_loja_loja_id");

        builder.HasOne(x => x.Campanha)
            .WithMany(x => x.Lojas)
            .HasForeignKey(x => x.CampanhaId)
            .HasConstraintName("fk_campanha_loja_campanha_campanha_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Loja)
            .WithMany(x => x.Campanhas)
            .HasForeignKey(x => x.LojaId)
            .HasConstraintName("fk_campanha_loja_loja_loja_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
