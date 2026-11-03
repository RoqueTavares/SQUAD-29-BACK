using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;

namespace RSIV.Tests.Vouchers;

public class VoucherModelTests
{
    [Fact]
    public void Voucher_mapeia_colunas_indices_e_fks_da_b23()
    {
        using var db = CriarContexto();
        var voucher = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(Voucher));

        Assert.NotNull(voucher);
        Assert.Equal("Voucher", voucher.GetTableName());
        Assert.Equal("uuid", voucher.FindProperty(nameof(Voucher.Id))!.GetColumnType());
        Assert.Equal("codigo", voucher.FindProperty(nameof(Voucher.Codigo))!.GetColumnName());
        Assert.Equal("data_fim_validade", voucher.FindProperty(nameof(Voucher.DataFimValidade))!.GetColumnName());
        Assert.Equal("data_utilizacao", voucher.FindProperty(nameof(Voucher.DataUtilizacao))!.GetColumnName());
        Assert.Equal(typeof(StatusVoucher), voucher.FindProperty(nameof(Voucher.Status))!.ClrType);

        var codigoIndex = voucher.GetIndexes()
            .Single(i => i.Properties.Any(p => p.Name == nameof(Voucher.Codigo)));
        Assert.True(codigoIndex.IsUnique);
        Assert.Contains(voucher.GetIndexes(), i => i.Properties.Any(p => p.Name == nameof(Voucher.ClienteId)));

        Assert.Contains(voucher.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Campanha));
        Assert.Contains(voucher.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Cliente));
        Assert.Contains(voucher.GetCheckConstraints(), c => c.Name == "ck_voucher_status");
    }

    [Fact]
    public void VoucherHistorico_mapeia_colunas_e_status_da_b23()
    {
        using var db = CriarContexto();
        var historico = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(VoucherHistorico));

        Assert.NotNull(historico);
        Assert.Equal("Voucher_Historico", historico.GetTableName());
        Assert.Equal("data_evento", historico.FindProperty(nameof(VoucherHistorico.DataEvento))!.GetColumnName());
        Assert.Equal("origem", historico.FindProperty(nameof(VoucherHistorico.Origem))!.GetColumnName());
        Assert.Equal(50, historico.FindProperty(nameof(VoucherHistorico.Origem))!.GetMaxLength());
        Assert.Equal(typeof(StatusVoucher?), historico.FindProperty(nameof(VoucherHistorico.StatusAnterior))!.ClrType);
        Assert.Equal(typeof(StatusVoucher), historico.FindProperty(nameof(VoucherHistorico.StatusNovo))!.ClrType);
        Assert.Contains(historico.GetCheckConstraints(), c => c.Name == "ck_voucher_historico_status_anterior");
        Assert.Contains(historico.GetCheckConstraints(), c => c.Name == "ck_voucher_historico_status_novo");
    }

    [Fact]
    public void StatusVoucher_tem_os_quatro_valores_do_ciclo_de_vida()
    {
        Assert.Equal(
            new[] { StatusVoucher.Disponivel, StatusVoucher.Utilizado, StatusVoucher.Expirado, StatusVoucher.Cancelado },
            Enum.GetValues<StatusVoucher>());
    }

    private static AppDbContext CriarContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=rsiv;Username=rsiv_user")
            .Options);
}
