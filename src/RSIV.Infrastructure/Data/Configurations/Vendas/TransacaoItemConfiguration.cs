using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Vendas;

namespace RSIV.Infrastructure.Data.Configurations.Vendas;

public class TransacaoItemConfiguration : IEntityTypeConfiguration<TransacaoItem>
{
    public void Configure(EntityTypeBuilder<TransacaoItem> builder)
    {
        builder.ToTable("Transacao_Item");

        builder.HasKey(x => x.Id).HasName("pk_transacao_item");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.TransacaoId).HasColumnName("transacao_id").HasColumnType("uuid");
        builder.Property(x => x.ProdutoId).HasColumnName("produto_id").HasColumnType("uuid").IsRequired();
        builder.Property(x => x.CategoriaId).HasColumnName("categoria_id").HasColumnType("uuid");
        builder.Property(x => x.Descricao).HasColumnName("descricao").HasMaxLength(500);
        builder.Property(x => x.Quantidade).HasColumnName("quantidade").HasColumnType("integer");
        builder.Property(x => x.ValorUnitario).HasColumnName("valor_unitario").HasPrecision(18, 2);
        builder.Property(x => x.ValorTotal).HasColumnName("valor_total").HasPrecision(18, 2);

        builder.HasIndex(x => x.TransacaoId).HasDatabaseName("ix_transacao_item_transacao_id");

        builder.HasOne(x => x.Transacao)
            .WithMany(x => x.Itens)
            .HasForeignKey(x => x.TransacaoId)
            .HasConstraintName("fk_transacao_item_transacao_compra_transacao_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
