using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class VoucherHistoricoConfiguration : IEntityTypeConfiguration<VoucherHistorico>
{
    public void Configure(EntityTypeBuilder<VoucherHistorico> builder)
    {
        builder.ToTable("Voucher_Historico", table =>
        {
            table.HasCheckConstraint(
                "ck_voucher_historico_status_anterior",
                "status_anterior IS NULL OR status_anterior IN ('Disponível', 'Utilizado', 'Expirado', 'Cancelado')");
            table.HasCheckConstraint(
                "ck_voucher_historico_status_novo",
                "status_novo IN ('Disponível', 'Utilizado', 'Expirado', 'Cancelado')");
        });

        builder.HasKey(x => x.Id).HasName("pk_voucher_historico");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.VoucherId).HasColumnName("voucher_id").HasColumnType("uuid");
        builder.Property(x => x.UsuarioId).HasColumnName("usuario_id").HasColumnType("uuid");
        builder.Property(x => x.StatusAnterior).HasColumnName("status_anterior").HasMaxLength(30);
        builder.Property(x => x.StatusNovo).HasColumnName("status_novo").HasMaxLength(30).IsRequired();
        builder.Property(x => x.DataAlteracao).HasColumnName("data_alteracao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.Observacao).HasColumnName("observacao").HasColumnType("text");

        builder.HasIndex(x => x.VoucherId).HasDatabaseName("ix_voucher_historico_voucher_id");
        builder.HasIndex(x => x.UsuarioId).HasDatabaseName("ix_voucher_historico_usuario_id");

        builder.HasOne(x => x.Voucher)
            .WithMany(x => x.Historico)
            .HasForeignKey(x => x.VoucherId)
            .HasConstraintName("fk_voucher_historico_voucher_voucher_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .HasConstraintName("fk_voucher_historico_usuario_usuario_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
