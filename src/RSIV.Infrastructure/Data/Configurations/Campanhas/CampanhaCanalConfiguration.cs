using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class CampanhaCanalConfiguration : IEntityTypeConfiguration<CampanhaCanal>
{
    public void Configure(EntityTypeBuilder<CampanhaCanal> builder)
    {
        builder.ToTable("Campanha_Canal");

        builder.HasKey(x => new { x.CampanhaId, x.CanalId }).HasName("pk_campanha_canal");

        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id").HasColumnType("uuid");
        builder.Property(x => x.CanalId).HasColumnName("canal_id").HasColumnType("uuid");

        builder.HasIndex(x => x.CanalId).HasDatabaseName("ix_campanha_canal_canal_id");

        builder.HasOne(x => x.Campanha)
            .WithMany(x => x.Canais)
            .HasForeignKey(x => x.CampanhaId)
            .HasConstraintName("fk_campanha_canal_campanha_campanha_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Canal)
            .WithMany(x => x.Campanhas)
            .HasForeignKey(x => x.CanalId)
            .HasConstraintName("fk_campanha_canal_canal_canal_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
