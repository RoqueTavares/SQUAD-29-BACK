using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class CampanhaRegraConfiguration : IEntityTypeConfiguration<CampanhaRegra>
{
    public void Configure(EntityTypeBuilder<CampanhaRegra> builder)
    {
        builder.ToTable("Campanha_Regra");

        builder.HasKey(x => x.Id).HasName("pk_campanha_regra");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id").HasColumnType("uuid");
        builder.Property(x => x.TipoRegraId).HasColumnName("tipo_regra_id").HasColumnType("uuid");
        builder.Property(x => x.Descricao).HasColumnName("descricao").HasColumnType("text");
        builder.Property(x => x.Valor).HasColumnName("valor").HasPrecision(18, 2);
        builder.Property(x => x.Quantidade).HasColumnName("quantidade").HasColumnType("integer");
        builder.Property(x => x.Configuracao).HasColumnName("configuracao").HasColumnType("jsonb");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.CampanhaId).HasDatabaseName("ix_campanha_regra_campanha_id");
        builder.HasIndex(x => x.TipoRegraId).HasDatabaseName("ix_campanha_regra_tipo_regra_id");

        builder.HasOne(x => x.Campanha)
            .WithMany(x => x.Regras)
            .HasForeignKey(x => x.CampanhaId)
            .HasConstraintName("fk_campanha_regra_campanha_campanha_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TipoRegra)
            .WithMany(x => x.Regras)
            .HasForeignKey(x => x.TipoRegraId)
            .HasConstraintName("fk_campanha_regra_tipo_regra_tipo_regra_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
