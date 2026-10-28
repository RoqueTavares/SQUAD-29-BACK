using RSIV.Domain.Campanhas;
using RSIV.Domain.Campanhas.Avaliadores;
using RSIV.Domain.Enums;
using RSIV.Domain.Vendas;

namespace RSIV.Tests.Regras;

public class MotorDeRegrasTests
{
    private static readonly MotorDeRegras Motor = new(
    [
        new AvaliadorValorMinimo(),
        new AvaliadorItemEspecifico(),
        new AvaliadorCategoria()
    ]);

    [Fact]
    public void Campanha_sem_regras_e_elegivel()
    {
        var campanha = CampanhaCom();

        Assert.True(Motor.Avaliar(campanha, Contexto(0m)));
    }

    [Fact]
    public void Valor_minimo_atingido_aprova()
    {
        var campanha = CampanhaCom(RegraValorMinimo(100m));

        Assert.True(Motor.Avaliar(campanha, Contexto(100m)));
    }

    [Fact]
    public void Valor_acima_do_minimo_aprova()
    {
        var campanha = CampanhaCom(RegraValorMinimo(100m));

        Assert.True(Motor.Avaliar(campanha, Contexto(250m)));
    }

    [Fact]
    public void Valor_abaixo_do_minimo_reprova()
    {
        var campanha = CampanhaCom(RegraValorMinimo(100m));

        Assert.False(Motor.Avaliar(campanha, Contexto(99.99m)));
    }

    [Fact]
    public void Item_especifico_presente_aprova()
    {
        var produto = Guid.NewGuid();
        var campanha = CampanhaCom(RegraItem(produto));

        Assert.True(Motor.Avaliar(campanha, Contexto(50m, Item(produto: produto))));
    }

    [Fact]
    public void Item_especifico_presente_entre_outros_itens_aprova()
    {
        var produto = Guid.NewGuid();
        var campanha = CampanhaCom(RegraItem(produto));

        var contexto = Contexto(80m, Item(), Item(produto: produto), Item());

        Assert.True(Motor.Avaliar(campanha, contexto));
    }

    [Fact]
    public void Item_especifico_ausente_reprova()
    {
        var campanha = CampanhaCom(RegraItem(Guid.NewGuid()));

        Assert.False(Motor.Avaliar(campanha, Contexto(50m, Item(produto: Guid.NewGuid()))));
    }

    [Fact]
    public void Categoria_presente_aprova()
    {
        var categoria = Guid.NewGuid();
        var campanha = CampanhaCom(RegraCategoria(categoria));

        Assert.True(Motor.Avaliar(campanha, Contexto(50m, Item(categoria: categoria))));
    }

    [Fact]
    public void Categoria_ausente_reprova()
    {
        var campanha = CampanhaCom(RegraCategoria(Guid.NewGuid()));

        Assert.False(Motor.Avaliar(campanha, Contexto(50m, Item(categoria: Guid.NewGuid()))));
    }

    [Fact]
    public void Multiplas_regras_todas_satisfeitas_aprova()
    {
        var produto = Guid.NewGuid();
        var categoria = Guid.NewGuid();
        var campanha = CampanhaCom(
            RegraValorMinimo(100m),
            RegraItem(produto),
            RegraCategoria(categoria));

        var contexto = Contexto(120m, Item(produto: produto, categoria: categoria));

        Assert.True(Motor.Avaliar(campanha, contexto));
    }

    [Fact]
    public void Multiplas_regras_uma_falha_reprova()
    {
        var produto = Guid.NewGuid();
        var campanha = CampanhaCom(
            RegraValorMinimo(100m),
            RegraItem(produto));

        // valor ok, mas o produto exigido não está na compra
        var contexto = Contexto(120m, Item(produto: Guid.NewGuid()));

        Assert.False(Motor.Avaliar(campanha, contexto));
    }

    [Fact]
    public void Multiplas_regras_nenhuma_satisfeita_reprova()
    {
        var campanha = CampanhaCom(
            RegraValorMinimo(100m),
            RegraItem(Guid.NewGuid()),
            RegraCategoria(Guid.NewGuid()));

        var contexto = Contexto(20m, Item(produto: Guid.NewGuid(), categoria: Guid.NewGuid()));

        Assert.False(Motor.Avaliar(campanha, contexto));
    }

    // Regras que o validador de publicação barra: mesmo que cheguem ao motor, nunca aprovam.
    public static TheoryData<CampanhaRegra> RegrasMalConfiguradas => new()
    {
        new CampanhaRegra { Id = Guid.NewGuid(), Valor = null, TipoRegra = Tipo(TipoRegraCodigo.ValorMinimo) },
        RegraItem(),
        RegraCategoria(),
    };

    [Theory]
    [MemberData(nameof(RegrasMalConfiguradas))]
    public void Regra_mal_configurada_nunca_aprova(CampanhaRegra regra)
    {
        var campanha = CampanhaCom(regra);

        Assert.False(Motor.Avaliar(campanha, Contexto(1_000m, Item(categoria: Guid.NewGuid()))));
    }

    [Fact]
    public void Lanca_quando_nao_ha_avaliador_para_o_tipo()
    {
        var motor = new MotorDeRegras([new AvaliadorValorMinimo()]);
        var campanha = CampanhaCom(RegraItem(Guid.NewGuid()));

        Assert.Throws<InvalidOperationException>(() => motor.Avaliar(campanha, Contexto(10m)));
    }

    [Fact]
    public void Permite_acrescentar_novo_avaliador_sem_alterar_o_motor()
    {
        var clientePermitido = Guid.NewGuid();
        var motor = new MotorDeRegras([new AvaliadorClienteEspecifico(clientePermitido)]);
        var campanha = CampanhaCom(new CampanhaRegra
        {
            Id = Guid.NewGuid(),
            TipoRegra = Tipo(AvaliadorClienteEspecifico.Codigo)
        });

        var permitido = new ContextoTransacao(clientePermitido, Guid.NewGuid(), 0m, []);
        var outro = new ContextoTransacao(Guid.NewGuid(), Guid.NewGuid(), 0m, []);

        Assert.True(motor.Avaliar(campanha, permitido));
        Assert.False(motor.Avaliar(campanha, outro));
    }

    // Avaliador de exemplo que demonstra a extensibilidade: um novo tipo de regra
    // é adicionado só implementando IAvaliadorRegra, sem tocar no MotorDeRegras.
    private sealed class AvaliadorClienteEspecifico(Guid clientePermitido) : IAvaliadorRegra
    {
        public const string Codigo = "CLIENTE_ESPECIFICO";
        public string TipoRegra => Codigo;
        public bool Avalia(CampanhaRegra regra, ContextoTransacao contexto)
            => contexto.ClienteId == clientePermitido;
    }

    private static CampanhaRegra RegraValorMinimo(decimal valor) =>
        new() { Id = Guid.NewGuid(), Valor = valor, TipoRegra = Tipo(TipoRegraCodigo.ValorMinimo) };

    private static CampanhaRegra RegraItem(params Guid[] produtos) =>
        new()
        {
            Id = Guid.NewGuid(),
            Configuracao = ConfiguracaoRegra.SerializarProdutoIds(produtos),
            TipoRegra = Tipo(TipoRegraCodigo.ItemEspecifico)
        };

    private static CampanhaRegra RegraCategoria(params Guid[] categorias) =>
        new()
        {
            Id = Guid.NewGuid(),
            Configuracao = ConfiguracaoRegra.SerializarCategoriaIds(categorias),
            TipoRegra = Tipo(TipoRegraCodigo.Categoria)
        };

    private static TipoRegra Tipo(string codigo) =>
        new() { Id = Guid.NewGuid(), Codigo = codigo, Nome = codigo };

    private static Campanha CampanhaCom(params CampanhaRegra[] regras)
    {
        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = "Campanha teste",
            Status = StatusCampanha.Ativa
        };

        foreach (var regra in regras)
        {
            regra.CampanhaId = campanha.Id;
            campanha.Regras.Add(regra);
        }

        return campanha;
    }

    private static ContextoTransacao Contexto(decimal valorTotal, params ItemTransacao[] itens) =>
        new(Guid.NewGuid(), Guid.NewGuid(), valorTotal, itens);

    private static ItemTransacao Item(Guid? produto = null, Guid? categoria = null) =>
        new(produto ?? Guid.NewGuid(), categoria, 1, 10m);
}
