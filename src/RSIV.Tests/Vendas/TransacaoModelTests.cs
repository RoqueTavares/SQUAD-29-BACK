using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Tests.Vendas;

public class TransacaoModelTests
{
    [Fact]
    public void TransacaoCompra_mapeia_venda_unica_resultado_e_fks_da_b24()
    {
        using var db = CriarContexto();
        var transacao = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(TransacaoCompra));

        Assert.NotNull(transacao);
        Assert.Equal("Transacao_Compra", transacao.GetTableName());
        Assert.Equal("venda_id", transacao.FindProperty(nameof(TransacaoCompra.VendaId))!.GetColumnName());
        Assert.Equal(typeof(Guid), transacao.FindProperty(nameof(TransacaoCompra.VendaId))!.ClrType);
        Assert.False(transacao.FindProperty(nameof(TransacaoCompra.VendaId))!.IsNullable);
        Assert.Equal("resultado_voucher", transacao.FindProperty(nameof(TransacaoCompra.ResultadoVoucher))!.GetColumnName());
        Assert.Equal(30, transacao.FindProperty(nameof(TransacaoCompra.ResultadoVoucher))!.GetMaxLength());
        Assert.False(transacao.FindProperty(nameof(TransacaoCompra.ResultadoVoucher))!.IsNullable);
        Assert.Equal(typeof(Guid?), transacao.FindProperty(nameof(TransacaoCompra.VoucherId))!.ClrType);

        var vendaIndex = transacao.GetIndexes()
            .Single(i => i.Properties.Any(p => p.Name == nameof(TransacaoCompra.VendaId)));
        Assert.True(vendaIndex.IsUnique);

        Assert.Contains(transacao.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Cliente));
        Assert.Contains(transacao.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Loja));
        Assert.Contains(transacao.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Canal));
        Assert.Contains(transacao.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Voucher));
    }

    [Fact]
    public void TransacaoItem_mapeia_produto_categoria_e_vinculo_da_b24()
    {
        using var db = CriarContexto();
        var item = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(TransacaoItem));

        Assert.NotNull(item);
        Assert.Equal("Transacao_Item", item.GetTableName());
        Assert.Equal("transacao_id", item.FindProperty(nameof(TransacaoItem.TransacaoId))!.GetColumnName());
        Assert.Equal("produto_id", item.FindProperty(nameof(TransacaoItem.ProdutoId))!.GetColumnName());
        Assert.False(item.FindProperty(nameof(TransacaoItem.ProdutoId))!.IsNullable);
        Assert.Equal("categoria_id", item.FindProperty(nameof(TransacaoItem.CategoriaId))!.GetColumnName());
        Assert.True(item.FindProperty(nameof(TransacaoItem.CategoriaId))!.IsNullable);

        var transacaoFk = item.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(TransacaoCompra));
        Assert.Equal(DeleteBehavior.Cascade, transacaoFk.DeleteBehavior);
        Assert.Contains(item.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(TransacaoItem.TransacaoId)));
    }

    private static AppDbContext CriarContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=rsiv;Username=rsiv_user")
            .Options);
}
