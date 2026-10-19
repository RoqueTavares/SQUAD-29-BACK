using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Comum;

namespace RSIV.Infrastructure.Data.Configurations.Comum;

public class LogOperacaoConfiguration : IEntityTypeConfiguration<LogOperacao>
{
    public void Configure(EntityTypeBuilder<LogOperacao> builder)
    {
        builder.ToTable("Log_Operacao");

        builder.HasKey(x => x.Id).HasName("pk_log_operacao");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.UsuarioId).HasColumnName("usuario_id").HasColumnType("uuid");
        builder.Property(x => x.Operacao).HasColumnName("operacao").HasMaxLength(50).IsRequired();
        builder.Property(x => x.Entidade).HasColumnName("entidade").HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntidadeId).HasColumnName("entidade_id").HasColumnType("uuid");
        builder.Property(x => x.DataOperacao).HasColumnName("data_operacao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.Detalhes).HasColumnName("detalhes").HasColumnType("text");

        builder.HasIndex(x => x.UsuarioId).HasDatabaseName("ix_log_operacao_usuario_id");

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .HasConstraintName("fk_log_operacao_usuario_usuario_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
