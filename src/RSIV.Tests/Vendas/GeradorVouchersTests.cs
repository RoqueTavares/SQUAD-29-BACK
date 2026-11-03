using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RSIV.Domain.Campanhas;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Vendas;

public class GeradorVouchersTests
{
    private static GeradorVouchers NovoGerador(AppDbContext db) =>
        new(db, CenarioVendas.NovoMotor(), NullLogger<GeradorVouchers>.Instance);

    [Fact]
    public async Task Gera_voucher_disponivel_para_campanha_ativa_elegivel()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        var transacaoId = await CenarioVendas.SemearTransacaoAsync(db, cenario, 100m, (Guid.NewGuid(), null, 1, 100m));

        var geradas = await NovoGerador(db).GerarAsync(transacaoId);

        Assert.Equal(1, geradas);
        var voucher = await db.Vouchers.AsNoTracking().Include(v => v.Historico).SingleAsync();
        Assert.Equal(StatusVoucher.Disponivel, voucher.Status);
        Assert.Equal(cenario.CampanhaId, voucher.CampanhaId);
        Assert.Equal(cenario.ClienteId, voucher.ClienteId);
        Assert.Equal(transacaoId, voucher.TransacaoOrigemId);
        Assert.Matches(new Regex("^RSIV-[A-Z2-9]{4}-[A-Z2-9]{4}$"), voucher.Codigo);
        Assert.NotNull(voucher.DataValidade);
        Assert.True(voucher.DataValidade > DateTime.UtcNow);
        var historico = Assert.Single(voucher.Historico);
        Assert.Null(historico.StatusAnterior);
        Assert.Equal(StatusVoucher.Disponivel, historico.StatusNovo);
    }

    [Fact]
    public async Task Reprocessar_a_mesma_compra_nao_gera_voucher_duplicado()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        var transacaoId = await CenarioVendas.SemearTransacaoAsync(db, cenario, 100m, (Guid.NewGuid(), null, 1, 100m));
        var gerador = NovoGerador(db);

        Assert.Equal(1, await gerador.GerarAsync(transacaoId));
        Assert.Equal(0, await gerador.GerarAsync(transacaoId));

        Assert.Equal(1, await db.Vouchers.CountAsync());
        Assert.Equal(1, await db.VouchersHistorico.CountAsync());
    }

    [Fact]
    public async Task Gera_um_voucher_por_campanha_elegivel_com_codigos_distintos()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        await CenarioVendas.SemearCampanhaAdicionalAsync(db, cenario);
        var transacaoId = await CenarioVendas.SemearTransacaoAsync(db, cenario, 100m, (Guid.NewGuid(), null, 1, 100m));

        Assert.Equal(2, await NovoGerador(db).GerarAsync(transacaoId));

        var codigos = await db.Vouchers.Select(v => v.Codigo).ToListAsync();
        Assert.Equal(2, codigos.Distinct().Count());
    }

    [Fact]
    public async Task Nao_gera_quando_as_regras_da_campanha_nao_sao_atendidas()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db, valorMinimoDaRegra: 500m);
        var transacaoId = await CenarioVendas.SemearTransacaoAsync(db, cenario, 100m, (Guid.NewGuid(), null, 1, 100m));

        Assert.Equal(0, await NovoGerador(db).GerarAsync(transacaoId));
        Assert.Empty(db.Vouchers);
    }

    [Theory]
    [InlineData(false, -1, 30)]   // não publicada: Inativa
    [InlineData(true, 2, 30)]     // começa no futuro: Agendada
    [InlineData(true, -30, -2)]   // já terminou: Encerrada
    public async Task Nao_gera_para_campanha_que_nao_esta_ativa(bool publicada, int inicioEmDias, int fimEmDias)
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db, publicada: publicada, inicioEmDias: inicioEmDias, fimEmDias: fimEmDias);
        var transacaoId = await CenarioVendas.SemearTransacaoAsync(db, cenario, 100m, (Guid.NewGuid(), null, 1, 100m));

        Assert.Equal(0, await NovoGerador(db).GerarAsync(transacaoId));
    }

    [Fact]
    public async Task Nao_gera_para_campanha_de_outra_loja()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        var outraLoja = cenario with { LojaId = Guid.NewGuid() };
        var transacaoId = await CenarioVendas.SemearTransacaoAsync(db, outraLoja, 100m, (Guid.NewGuid(), null, 1, 100m));

        Assert.Equal(0, await NovoGerador(db).GerarAsync(transacaoId));
    }

    [Fact]
    public async Task Compra_inexistente_nao_gera_nada()
    {
        await using var db = CenarioVendas.NovoBanco();

        Assert.Equal(0, await NovoGerador(db).GerarAsync(Guid.NewGuid()));
    }
}
