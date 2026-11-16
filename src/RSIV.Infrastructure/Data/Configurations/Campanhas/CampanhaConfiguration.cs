using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class CampanhaConfiguration : IEntityTypeConfiguration<Campanha>
{
    public void Configure(EntityTypeBuilder<Campanha> builder)
    {
        builder.ToTable("Campanha", t =>
        {
            t.HasCheckConstraint("ck_campanha_periodo", "data_fim >= data_inicio");
        });

        builder.HasKey(x => x.Id).HasName("pk_campanha");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Descricao).HasColumnName("descricao").HasColumnType("text");
        builder.Property(x => x.GrupoId).HasColumnName("grupo_id").HasColumnType("uuid");
        builder.Property(x => x.DataInicio).HasColumnName("data_inicio").HasColumnType("timestamp with time zone");
        builder.Property(x => x.DataFim).HasColumnName("data_fim").HasColumnType("timestamp with time zone");
        builder.Property(x => x.TipoBeneficioId).HasColumnName("tipo_beneficio_id").HasColumnType("uuid");
        builder.Property(x => x.ValorBeneficio).HasColumnName("valor_beneficio").HasPrecision(18, 2);
        builder.Property(x => x.ValorMaximoDesconto).HasColumnName("valor_maximo_desconto").HasPrecision(18, 2);
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
        builder.Property(x => x.GestorId).HasColumnName("gestor_id").HasColumnType("uuid");
        builder.Property(x => x.DataDecisao).HasColumnName("data_decisao").HasColumnType("timestamp with time zone");
        builder.Property(x => x.JustificativaRejeicao).HasColumnName("justificativa_rejeicao").HasColumnType("text");
        builder.Property(x => x.DataPublicacao).HasColumnName("data_publicacao").HasColumnType("timestamp with time zone");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.GrupoId).HasDatabaseName("ix_campanha_grupo_id");
        builder.HasIndex(x => x.TipoBeneficioId).HasDatabaseName("ix_campanha_tipo_beneficio_id");
        builder.HasIndex(x => x.GestorId).HasDatabaseName("ix_campanha_gestor_id");

        builder.HasOne(x => x.Grupo)
            .WithMany(x => x.Campanhas)
            .HasForeignKey(x => x.GrupoId)
            .HasConstraintName("fk_campanha_grupo_lojas_grupo_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TipoBeneficio)
            .WithMany(x => x.Campanhas)
            .HasForeignKey(x => x.TipoBeneficioId)
            .HasConstraintName("fk_campanha_tipo_beneficio_tipo_beneficio_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Gestor)
            .WithMany()
            .HasForeignKey(x => x.GestorId)
            .HasConstraintName("fk_campanha_usuario_gestor_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
