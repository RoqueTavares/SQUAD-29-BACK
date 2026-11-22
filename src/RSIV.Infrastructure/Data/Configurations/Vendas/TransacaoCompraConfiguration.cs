using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Vendas;

namespace RSIV.Infrastructure.Data.Configurations.Vendas;

public class TransacaoCompraConfiguration : IEntityTypeConfiguration<TransacaoCompra>
{
    public void Configure(EntityTypeBuilder<TransacaoCompra> builder)
    {
        builder.ToTable("Transacao_Compra");

        builder.HasKey(x => x.Id).HasName("pk_transacao_compra");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.VendaId).HasColumnName("venda_id").HasColumnType("uuid").IsRequired();
        builder.Property(x => x.ClienteId).HasColumnName("cliente_id").HasColumnType("uuid");
        builder.Property(x => x.LojaId).HasColumnName("loja_id").HasColumnType("uuid");
        builder.Property(x => x.CanalId).HasColumnName("canal_id").HasColumnType("uuid");
        builder.Property(x => x.VoucherId).HasColumnName("voucher_id").HasColumnType("uuid");
        builder.Property(x => x.ValorTotal).HasColumnName("valor_total").HasPrecision(18, 2);
        builder.Property(x => x.ValorDesconto).HasColumnName("valor_desconto").HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.CodigoVoucherInformado).HasColumnName("codigo_voucher_informado").HasMaxLength(50);
        builder.Property(x => x.MotivoRejeicaoVoucher).HasColumnName("motivo_rejeicao_voucher").HasMaxLength(500);
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
        builder.Property(x => x.ResultadoVoucher).HasColumnName("resultado_voucher").HasMaxLength(30).IsRequired();
        builder.Property(x => x.DataCompra).HasColumnName("data_compra").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => new { x.TenantId, x.VendaId }).IsUnique().HasDatabaseName("ux_transacao_compra_venda_id");
        builder.HasIndex(x => x.ClienteId).HasDatabaseName("ix_transacao_compra_cliente_id");
        builder.HasIndex(x => x.LojaId).HasDatabaseName("ix_transacao_compra_loja_id");
        builder.HasIndex(x => x.CanalId).HasDatabaseName("ix_transacao_compra_canal_id");
        builder.HasIndex(x => x.VoucherId).HasDatabaseName("ix_transacao_compra_voucher_id");

        builder.HasOne(x => x.Cliente)
            .WithMany(x => x.Transacoes)
            .HasForeignKey(x => x.ClienteId)
            .HasConstraintName("fk_transacao_compra_cliente_cliente_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Loja)
            .WithMany(x => x.Transacoes)
            .HasForeignKey(x => x.LojaId)
            .HasConstraintName("fk_transacao_compra_loja_loja_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Canal)
            .WithMany(x => x.Transacoes)
            .HasForeignKey(x => x.CanalId)
            .HasConstraintName("fk_transacao_compra_canal_canal_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Voucher)
            .WithMany(x => x.Transacoes)
            .HasForeignKey(x => x.VoucherId)
            .HasConstraintName("fk_transacao_compra_voucher_voucher_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
