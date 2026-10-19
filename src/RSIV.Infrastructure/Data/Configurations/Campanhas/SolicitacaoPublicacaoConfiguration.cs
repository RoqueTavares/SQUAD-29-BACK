using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class SolicitacaoPublicacaoConfiguration : IEntityTypeConfiguration<SolicitacaoPublicacao>
{
    public void Configure(EntityTypeBuilder<SolicitacaoPublicacao> builder)
    {
        builder.ToTable("Solicitacao_Publicacao");

        builder.HasKey(x => x.Id).HasName("pk_solicitacao_publicacao");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id").HasColumnType("uuid");
        builder.Property(x => x.SolicitanteId).HasColumnName("solicitante_id").HasColumnType("uuid");
        builder.Property(x => x.AnalistaId).HasColumnName("analista_id").HasColumnType("uuid");
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
        builder.Property(x => x.DataSolicitacao).HasColumnName("data_solicitacao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.DataAnalise).HasColumnName("data_analise").HasColumnType("timestamp with time zone");
        builder.Property(x => x.Observacao).HasColumnName("observacao").HasColumnType("text");

        builder.HasIndex(x => x.CampanhaId).HasDatabaseName("ix_solicitacao_publicacao_campanha_id");
        builder.HasIndex(x => x.SolicitanteId).HasDatabaseName("ix_solicitacao_publicacao_solicitante_id");
        builder.HasIndex(x => x.AnalistaId).HasDatabaseName("ix_solicitacao_publicacao_analista_id");

        builder.HasOne(x => x.Campanha)
            .WithMany(x => x.Solicitacoes)
            .HasForeignKey(x => x.CampanhaId)
            .HasConstraintName("fk_solicitacao_publicacao_campanha_campanha_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Solicitante)
            .WithMany()
            .HasForeignKey(x => x.SolicitanteId)
            .HasConstraintName("fk_solicitacao_publicacao_usuario_solicitante_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Analista)
            .WithMany()
            .HasForeignKey(x => x.AnalistaId)
            .HasConstraintName("fk_solicitacao_publicacao_usuario_analista_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
