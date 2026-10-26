using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class RestricaoCampanhaConfiguration : IEntityTypeConfiguration<RestricaoCampanha>
{
    public void Configure(EntityTypeBuilder<RestricaoCampanha> builder)
    {
        builder.ToTable("Restricoes_Campanha", t =>
        {
            t.HasCheckConstraint(
                "ck_restricoes_campanha_validade",
                "data_fim_validade IS NULL OR data_inicio_validade IS NULL OR data_fim_validade >= data_inicio_validade");
        });

        builder.HasKey(x => x.Id).HasName("pk_restricoes_campanha");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id").HasColumnType("uuid");
        builder.Property(x => x.ValorMinimo).HasColumnName("valor_minimo").HasPrecision(18, 2);
        builder.Property(x => x.LimiteUsoCliente).HasColumnName("limite_uso_cliente").HasColumnType("integer");
        builder.Property(x => x.DataInicioValidade).HasColumnName("data_inicio_validade").HasColumnType("timestamp with time zone");
        builder.Property(x => x.DataFimValidade).HasColumnName("data_fim_validade").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.CampanhaId).IsUnique().HasDatabaseName("ux_restricoes_campanha_campanha_id");

        builder.HasOne(x => x.Campanha)
            .WithOne(x => x.Restricao)
            .HasForeignKey<RestricaoCampanha>(x => x.CampanhaId)
            .HasConstraintName("fk_restricoes_campanha_campanha_campanha_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
