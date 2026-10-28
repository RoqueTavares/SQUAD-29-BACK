using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Campanhas;

public class CampanhaPublicacaoValidatorTests
{
    private const string ProdutoId = "3f2b8c1e-5d4a-4e6b-9c7d-1a2b3c4d5e6f";

    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"publicacao-{Guid.NewGuid()}")
        .Options);

    private CampanhaPublicacaoValidator Validador => new(_db);

    [Fact]
    public async Task Regras_bem_configuradas_nao_geram_pendencia()
    {
        var campanhaId = await CampanhaCompletaComRegras(
            Regra(TipoRegraCodigo.ValorMinimo, valor: 100m),
            Regra(TipoRegraCodigo.ItemEspecifico, configuracao: ConfiguracaoRegra.SerializarProdutoIds([Guid.NewGuid()])),
            Regra(TipoRegraCodigo.Categoria, configuracao: ConfiguracaoRegra.SerializarCategoriaIds([Guid.NewGuid()])));

        var pendencias = await Validador.ValidarAsync(campanhaId);

        Assert.Empty(pendencias);
    }

    [Fact]
    public async Task Campanha_sem_regras_gera_regra_obrigatoria()
    {
        var campanhaId = await CampanhaCompletaComRegras();

        var pendencia = Assert.Single(await Validador.ValidarAsync(campanhaId));

        Assert.Equal("REGRA_OBRIGATORIA", pendencia.Codigo);
        Assert.Equal("regras", pendencia.Campo);
    }

    public static TheoryData<string, decimal?, string?, string> RegrasInvalidas => new()
    {
        { TipoRegraCodigo.ValorMinimo, null, null, "regras[0].valor" },
        { TipoRegraCodigo.ValorMinimo, 0m, null, "regras[0].valor" },
        { TipoRegraCodigo.ValorMinimo, -10m, null, "regras[0].valor" },
        { TipoRegraCodigo.ItemEspecifico, null, null, "regras[0].produtoIds" },
        { TipoRegraCodigo.ItemEspecifico, null, """{"produto_ids":[]}""", "regras[0].produtoIds" },
        { TipoRegraCodigo.ItemEspecifico, null, "{ isso não é json", "regras[0].configuracao" },
        { TipoRegraCodigo.Categoria, null, null, "regras[0].categoriaIds" },
        { TipoRegraCodigo.Categoria, null, """{"categoria_ids":["nao-e-guid"]}""", "regras[0].categoriaIds" },
        { TipoRegraCodigo.Categoria, null, $$"""{"produto_ids":["{{ProdutoId}}"]}""", "regras[0].categoriaIds" },
        { "PERC", 10m, null, "regras[0].tipo" },
    };

    [Theory]
    [MemberData(nameof(RegrasInvalidas))]
    public async Task Regra_invalida_gera_pendencia_que_barra_a_publicacao(
        string codigo, decimal? valor, string? configuracao, string campoEsperado)
    {
        var campanhaId = await CampanhaCompletaComRegras(Regra(codigo, valor, configuracao));

        var pendencia = Assert.Single(await Validador.ValidarAsync(campanhaId));

        Assert.Equal("REGRA_INVALIDA", pendencia.Codigo);
        Assert.Equal(campoEsperado, pendencia.Campo);
    }

    [Fact]
    public async Task Regra_valida_nao_compensa_as_invalidas_e_cada_uma_e_apontada_pelo_indice()
    {
        var campanhaId = await CampanhaCompletaComRegras(
            Regra(TipoRegraCodigo.ValorMinimo, valor: 100m),
            Regra(TipoRegraCodigo.ItemEspecifico),
            Regra(TipoRegraCodigo.ValorMinimo, valor: 0m));

        var pendencias = await Validador.ValidarAsync(campanhaId);

        Assert.All(pendencias, p => Assert.Equal("REGRA_INVALIDA", p.Codigo));
        Assert.Equal(["regras[1].produtoIds", "regras[2].valor"], pendencias.Select(p => p.Campo));
    }

    private async Task<Guid> CampanhaCompletaComRegras(params CampanhaRegra[] regras)
    {
        var agora = DateTime.UtcNow;
        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = "Black Friday",
            DataInicio = agora,
            DataFim = agora.AddDays(10),
            Status = StatusCampanha.AguardandoAnalise,
            TipoBeneficio = new TipoBeneficio { Id = Guid.NewGuid(), Codigo = "DESC", Nome = "Desconto", CreatedAt = agora },
            Restricao = new RestricaoCampanha
            {
                Id = Guid.NewGuid(),
                ValorMinimo = 100m,
                LimiteUsoCliente = 2,
                DataInicioValidade = agora,
                DataFimValidade = agora.AddDays(10)
            },
            CreatedAt = agora
        };

        for (var i = 0; i < regras.Length; i++)
        {
            regras[i].CreatedAt = agora.AddSeconds(i);
            campanha.Regras.Add(regras[i]);
        }

        _db.Campanhas.Add(campanha);
        await _db.SaveChangesAsync();
        return campanha.Id;
    }

    private static CampanhaRegra Regra(string codigo, decimal? valor = null, string? configuracao = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            TipoRegra = new TipoRegra { Id = Guid.NewGuid(), Codigo = codigo, Nome = codigo, CreatedAt = DateTime.UtcNow },
            Valor = valor,
            Configuracao = configuracao
        };
}
