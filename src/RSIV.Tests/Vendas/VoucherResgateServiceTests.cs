using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Vendas;

// Cobre a lógica do resgate (condição de status, data_utilizacao, histórico, 409).
// A corrida entre duas requisições simultâneas é decidida pelo UPDATE condicional no PostgreSQL
// e não pode ser reproduzida com o provedor InMemory: ver docs/DEMONSTRACAO.md.
public class VoucherResgateServiceTests
{
    [Fact]
    public async Task Resgata_voucher_disponivel_gravando_data_de_utilizacao_e_historico()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        var voucherId = await CenarioVendas.SemearVoucherAsync(db, cenario, "RSIV-TESTE-0001");
        var transacaoId = Guid.NewGuid();

        var resgatou = await new VoucherResgateService(db).TentarResgatarAsync(voucherId, transacaoId, null);

        Assert.True(resgatou);
        var voucher = await db.Vouchers.AsNoTracking().SingleAsync(v => v.Id == voucherId);
        Assert.Equal(StatusVoucher.Utilizado, voucher.Status);
        Assert.NotNull(voucher.DataUtilizacao);
        var historico = await db.VouchersHistorico.AsNoTracking().SingleAsync(h => h.VoucherId == voucherId);
        Assert.Equal(StatusVoucher.Disponivel, historico.StatusAnterior);
        Assert.Equal(StatusVoucher.Utilizado, historico.StatusNovo);
        Assert.Contains(transacaoId.ToString(), historico.Observacao);
    }

    [Fact]
    public async Task Segundo_resgate_do_mesmo_voucher_e_recusado_sem_novo_historico()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        var voucherId = await CenarioVendas.SemearVoucherAsync(db, cenario, "RSIV-TESTE-0002");
        var servico = new VoucherResgateService(db);

        Assert.True(await servico.TentarResgatarAsync(voucherId, null, null));
        Assert.False(await servico.TentarResgatarAsync(voucherId, null, null));

        Assert.Equal(1, await db.VouchersHistorico.CountAsync(h => h.VoucherId == voucherId));
    }

    [Fact]
    public async Task ResgatarAsync_lanca_conflito_409_quando_o_voucher_ja_foi_utilizado()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        var voucherId = await CenarioVendas.SemearVoucherAsync(db, cenario, "RSIV-TESTE-0003");
        var servico = new VoucherResgateService(db);
        await servico.ResgatarAsync(voucherId, null, null);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => servico.ResgatarAsync(voucherId, null, null));

        Assert.Equal("VOUCHER_JA_UTILIZADO", Assert.Single(erro.Erros).Codigo);
    }

    [Theory]
    [InlineData(StatusVoucher.Utilizado)]
    [InlineData(StatusVoucher.Cancelado)]
    [InlineData(StatusVoucher.Expirado)]
    public async Task So_resgata_voucher_com_status_disponivel(string status)
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        var voucherId = await CenarioVendas.SemearVoucherAsync(db, cenario, $"RSIV-{status}", status);

        Assert.False(await new VoucherResgateService(db).TentarResgatarAsync(voucherId, null, null));

        var voucher = await db.Vouchers.AsNoTracking().SingleAsync(v => v.Id == voucherId);
        Assert.Equal(status, voucher.Status);
        Assert.Null(voucher.DataUtilizacao);
        Assert.Empty(db.VouchersHistorico);
    }

    [Fact]
    public async Task Voucher_inexistente_nao_e_resgatado()
    {
        await using var db = CenarioVendas.NovoBanco();

        Assert.False(await new VoucherResgateService(db).TentarResgatarAsync(Guid.NewGuid(), null, null));
    }
}
