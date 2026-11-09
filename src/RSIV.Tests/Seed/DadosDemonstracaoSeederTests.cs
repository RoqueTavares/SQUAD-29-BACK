using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Seed;
using RSIV.Infrastructure.Services;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Seed;

public class DadosDemonstracaoSeederTests
{
    private static IConfiguration Config(bool habilitado) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { [DadosDemonstracaoSeeder.ChaveConfiguracao] = habilitado.ToString() })
        .Build();

    private static Task ExecutarAsync(AppDbContext db, bool habilitado = true) =>
        DadosDemonstracaoSeeder.ExecutarAsync(db, Config(habilitado), NullLogger.Instance);

    [Fact]
    public async Task Nao_cria_nada_quando_a_configuracao_esta_desligada()
    {
        await using var db = CenarioVendas.NovoBanco();

        await ExecutarAsync(db, habilitado: false);

        Assert.Empty(db.Clientes);
        Assert.Empty(db.Campanhas);
    }

    [Fact]
    public async Task Cria_clientes_lojas_canais_e_tres_campanhas_publicadas()
    {
        await using var db = CenarioVendas.NovoBanco();

        await ExecutarAsync(db);

        Assert.Equal(4, await db.Clientes.CountAsync());
        Assert.All(await db.Clientes.ToListAsync(), c => Assert.Equal(11, c.Cpf.Length));
        Assert.Equal(2, await db.Lojas.CountAsync());
        Assert.Equal(3, await db.Canais.CountAsync());

        var campanhas = await db.Campanhas
            .Include(c => c.Regras).ThenInclude(r => r.TipoRegra)
            .Include(c => c.Lojas).Include(c => c.Canais)
            .ToListAsync();
        Assert.Equal(3, campanhas.Count);
        Assert.All(campanhas, c =>
        {
            Assert.Equal(SituacaoCampanha.Ativa, SituacaoCampanhaRegras.Calcular(c, DateTime.UtcNow.Date));
            Assert.Equal(2, c.Lojas.Count);
            Assert.Equal(3, c.Canais.Count);
            Assert.NotNull(c.ValorBeneficio);
        });
        var tipos = campanhas.SelectMany(c => c.Regras).Select(r => r.TipoRegra.Codigo).ToHashSet();
        Assert.Equal(
            new HashSet<string> { TipoRegraCodigo.ValorMinimo, TipoRegraCodigo.ItemEspecifico, TipoRegraCodigo.Categoria },
            tipos);
    }

    [Fact]
    public async Task E_idempotente_ao_rodar_mais_de_uma_vez()
    {
        await using var db = CenarioVendas.NovoBanco();

        await ExecutarAsync(db);
        await ExecutarAsync(db);

        Assert.Equal(4, await db.Clientes.CountAsync());
        Assert.Equal(3, await db.Campanhas.CountAsync());
        Assert.Equal(5, await db.Vouchers.CountAsync());
    }

    [Fact]
    public async Task Vouchers_de_exemplo_cobrem_disponivel_expirado_derivado_e_utilizado()
    {
        await using var db = CenarioVendas.NovoBanco();
        await ExecutarAsync(db);
        var agora = DateTime.UtcNow;

        var vouchers = (await db.Vouchers.AsNoTracking().ToListAsync())
            .ToDictionary(v => v.Codigo, v => StatusVoucher.Derivar(v.Status, v.DataValidade, agora));

        Assert.Equal(StatusVoucher.Disponivel, vouchers[DadosDemonstracaoSeeder.CodigoValorMinimo]);
        Assert.Equal(StatusVoucher.Disponivel, vouchers[DadosDemonstracaoSeeder.CodigoItem]);
        Assert.Equal(StatusVoucher.Disponivel, vouchers[DadosDemonstracaoSeeder.CodigoCategoria]);
        Assert.Equal(StatusVoucher.Expirado, vouchers[DadosDemonstracaoSeeder.CodigoExpirado]);
        Assert.Equal(StatusVoucher.Utilizado, vouchers[DadosDemonstracaoSeeder.CodigoUtilizado]);
    }

    [Fact]
    public async Task Compra_de_cafe_e_suco_gera_vouchers_das_campanhas_de_item_e_de_categoria_mas_nao_da_de_valor_minimo()
    {
        await using var db = CenarioVendas.NovoBanco();
        await ExecutarAsync(db);
        var cenario = new Cenario(
            DadosDemonstracaoSeeder.ClienteBrunoId, DadosDemonstracaoSeeder.LojaCentroId, DadosDemonstracaoSeeder.CanalAppId,
            Guid.Empty, DadosDemonstracaoSeeder.GrupoId, Guid.Empty);
        var cafe = CatalogoDemonstracao.CafePremium;
        var suco = CatalogoDemonstracao.SucoDeLaranja;
        var total = cafe.Preco + 2 * suco.Preco; // 51,90: abaixo dos R$ 100 da campanha de valor mínimo
        var transacaoId = await CenarioVendas.SemearTransacaoAsync(
            db, cenario, total,
            (cafe.Id, cafe.CategoriaId, 1, cafe.Preco),
            (suco.Id, suco.CategoriaId, 2, suco.Preco));

        var gerador = new GeradorVouchers(db, CenarioVendas.NovoMotor(), NullLogger<GeradorVouchers>.Instance);
        var geradas = await gerador.GerarAsync(transacaoId);

        Assert.Equal(2, geradas);
        var campanhas = await db.Vouchers.Where(v => v.TransacaoOrigemId == transacaoId).Select(v => v.CampanhaId).ToListAsync();
        Assert.Contains(DadosDemonstracaoSeeder.CampanhaItemId, campanhas);
        Assert.Contains(DadosDemonstracaoSeeder.CampanhaCategoriaId, campanhas);
        Assert.DoesNotContain(DadosDemonstracaoSeeder.CampanhaValorMinimoId, campanhas);
    }

    [Fact]
    public async Task Nao_cria_nada_quando_o_banco_ja_tem_campanhas_de_outra_origem()
    {
        await using var db = CenarioVendas.NovoBanco();
        await CenarioVendas.SemearAsync(db);

        await ExecutarAsync(db);

        Assert.Equal(1, await db.Campanhas.CountAsync());
        Assert.Empty(db.Vouchers);
    }

    [Fact]
    public async Task Nao_duplica_quando_ja_existem_vouchers_com_prefixo_DEMO()
    {
        await using var db = CenarioVendas.NovoBanco();
        var cenario = await CenarioVendas.SemearAsync(db);
        db.Campanhas.RemoveRange(db.Campanhas);
        await db.SaveChangesAsync();
        db.Vouchers.Add(new Voucher
        {
            Id = Guid.NewGuid(), Codigo = "DEMO-DESC10", CampanhaId = cenario.CampanhaId, ClienteId = cenario.ClienteId,
            Status = StatusVoucher.Disponivel, DataGeracao = DateTime.UtcNow, CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        await ExecutarAsync(db);

        Assert.Empty(db.Campanhas);
        Assert.Equal(1, await db.Vouchers.CountAsync());
    }
}
