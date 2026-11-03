using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class VoucherHistoricoConfiguration : IEntityTypeConfiguration<VoucherHistorico>
{
    public void Configure(EntityTypeBuilder<VoucherHistorico> builder)
    {
        builder.ToTable("Voucher_Historico", table =>
        {
            table.HasCheckConstraint(
                "ck_voucher_historico_status_anterior",
                "status_anterior IS NULL OR status_anterior IN ('Disponivel', 'Utilizado', 'Expirado', 'Cancelado')");
            table.HasCheckConstraint(
                "ck_voucher_historico_status_novo",
                "status_novo IN ('Disponivel', 'Utilizado', 'Expirado', 'Cancelado')");
        });

        builder.HasKey(x => x.Id).HasName("pk_voucher_historico");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.VoucherId).HasColumnName("voucher_id").HasColumnType("uuid");
        builder.Property(x => x.UsuarioId).HasColumnName("usuario_id").HasColumnType("uuid");
        builder.Property(x => x.StatusAnterior).HasColumnName("status_anterior").HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.StatusNovo).HasColumnName("status_novo").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.DataEvento).HasColumnName("data_evento").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.Origem).HasColumnName("origem").HasMaxLength(50).IsRequired().HasDefaultValue("Sistema");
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
