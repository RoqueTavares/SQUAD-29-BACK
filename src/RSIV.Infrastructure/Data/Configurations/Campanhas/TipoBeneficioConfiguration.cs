using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class TipoBeneficioConfiguration : IEntityTypeConfiguration<TipoBeneficio>
{
    public void Configure(EntityTypeBuilder<TipoBeneficio> builder)
    {
        builder.ToTable("Tipo_Beneficio", t =>
        {
            t.HasCheckConstraint("ck_tipo_beneficio_unidade_valor", "unidade_valor IN ('PERCENTUAL', 'MONETARIO', 'PONTOS', 'UNIDADE')");
        });

        builder.HasKey(x => x.Id).HasName("pk_tipo_beneficio");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Codigo).HasColumnName("codigo").HasMaxLength(50).IsRequired();
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Descricao).HasColumnName("descricao").HasColumnType("text");
        builder.Property(x => x.UnidadeValor).HasColumnName("unidade_valor").HasMaxLength(30);
        builder.Property(x => x.Ativo).HasColumnName("ativo").HasColumnType("boolean").HasDefaultValue(true).HasSentinel(true);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("ux_tipo_beneficio_codigo");
    }
}
