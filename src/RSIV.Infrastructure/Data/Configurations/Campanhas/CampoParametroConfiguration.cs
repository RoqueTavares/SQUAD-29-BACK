using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class CampoParametroConfiguration : IEntityTypeConfiguration<CampoParametro>
{
    public void Configure(EntityTypeBuilder<CampoParametro> builder)
    {
        builder.ToTable("Campo_Parametro", t =>
        {
            t.HasCheckConstraint("ck_campo_parametro_tipo_dado", "tipo_dado IN ('TEXTO', 'NUMERO', 'DATA', 'BOOLEANO', 'SELECT', 'MULTISELECT')");
        });

        builder.HasKey(x => x.Id).HasName("pk_campo_parametro");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.TipoRegraId).HasColumnName("tipo_regra_id").HasColumnType("uuid");
        builder.Property(x => x.Chave).HasColumnName("chave").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Rotulo).HasColumnName("rotulo").HasMaxLength(200).IsRequired();
        builder.Property(x => x.TipoDado).HasColumnName("tipo_dado").HasMaxLength(30).IsRequired();
        builder.Property(x => x.Obrigatorio).HasColumnName("obrigatorio").HasColumnType("boolean").HasDefaultValue(false);
        builder.Property(x => x.Opcoes).HasColumnName("opcoes").HasColumnType("jsonb");
        builder.Property(x => x.Ordem).HasColumnName("ordem").HasColumnType("integer");
        builder.Property(x => x.Ativo).HasColumnName("ativo").HasColumnType("boolean").HasDefaultValue(true).HasSentinel(true);

        builder.HasIndex(x => new { x.TipoRegraId, x.Chave }).IsUnique().HasDatabaseName("ux_campo_parametro_tipo_regra_id_chave");

        builder.HasOne(x => x.TipoRegra)
            .WithMany(x => x.CamposParametro)
            .HasForeignKey(x => x.TipoRegraId)
            .HasConstraintName("fk_campo_parametro_tipo_regra_tipo_regra_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
