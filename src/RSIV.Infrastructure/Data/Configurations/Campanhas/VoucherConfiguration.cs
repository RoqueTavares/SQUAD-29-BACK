using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;

namespace RSIV.Infrastructure.Data.Configurations.Campanhas;

public class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
{
    public void Configure(EntityTypeBuilder<Voucher> builder)
    {
        builder.ToTable("Voucher", table =>
            table.HasCheckConstraint(
                "ck_voucher_status",
                "status IN ('Disponivel', 'Utilizado', 'Expirado', 'Cancelado')"));

        builder.HasKey(x => x.Id).HasName("pk_voucher");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Codigo).HasColumnName("codigo").HasMaxLength(50).IsRequired();
        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id").HasColumnType("uuid");
        builder.Property(x => x.ClienteId).HasColumnName("cliente_id").HasColumnType("uuid");
        builder.Property(x => x.TransacaoOrigemId).HasColumnName("transacao_origem_id").HasColumnType("uuid");
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
        builder.Property(x => x.DataGeracao).HasColumnName("data_geracao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.DataFimValidade).HasColumnName("data_fim_validade").HasColumnType("timestamp with time zone");
        builder.Property(x => x.DataUtilizacao).HasColumnName("data_utilizacao").HasColumnType("timestamp with time zone");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("ux_voucher_codigo");
        builder.HasIndex(x => x.CampanhaId).HasDatabaseName("ix_voucher_campanha_id");
        builder.HasIndex(x => x.ClienteId).HasDatabaseName("ix_voucher_cliente_id");
        // B30: uma compra gera no máximo um voucher por campanha, mesmo se reprocessada.
        builder.HasIndex(x => new { x.TransacaoOrigemId, x.CampanhaId })
            .IsUnique()
            .HasDatabaseName("ux_voucher_transacao_origem_id_campanha_id");

        builder.HasOne(x => x.Campanha)
            .WithMany(x => x.Vouchers)
            .HasForeignKey(x => x.CampanhaId)
            .HasConstraintName("fk_voucher_campanha_campanha_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Cliente)
            .WithMany(x => x.Vouchers)
            .HasForeignKey(x => x.ClienteId)
            .HasConstraintName("fk_voucher_cliente_cliente_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<RSIV.Domain.Vendas.TransacaoCompra>()
            .WithMany()
            .HasForeignKey(x => x.TransacaoOrigemId)
            .HasConstraintName("fk_voucher_transacao_compra_transacao_origem_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
