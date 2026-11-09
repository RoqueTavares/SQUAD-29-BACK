using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;

namespace RSIV.Tests.Restricoes;

public class ValidadorRestricoesTests
{
    private static readonly DateTime Inicio = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fim = new(2026, 11, 30, 23, 59, 59, DateTimeKind.Utc);

    private readonly ValidadorRestricoes _validador = new();

    [Fact]
    public void Aprova_quando_todas_as_restricoes_sao_atendidas()
    {
        var canal = CriarCanal();
        var campanha = CriarCampanha(
            Restricao(valorMinimo: 100m, limiteUso: 2, inicio: Inicio, fim: Fim),
            canal);
        var cliente = CriarCliente(CriarVoucher(campanha.Id, utilizado: true));

        var resultado = _validador.Validar(campanha, cliente, 100m, canal, Inicio.AddDays(10));

        Assert.True(resultado.Aprovado);
        Assert.Empty(resultado.Motivos);
    }

    [Fact]
    public void Rejeita_compra_abaixo_do_valor_minimo()
    {
        var campanha = CriarCampanha(Restricao(valorMinimo: 100m));
        var cliente = CriarCliente();

        var resultado = _validador.Validar(campanha, cliente, 90m, CriarCanal(), Inicio);

        Assert.False(resultado.Aprovado);
        Assert.Equal("VALOR_MINIMO_NAO_ATENDIDO", Assert.Single(resultado.Motivos).Codigo);
    }

    [Fact]
    public void Rejeita_quando_limite_por_cliente_foi_atingido()
    {
        var campanha = CriarCampanha(Restricao(limiteUso: 1));
        var cliente = CriarCliente(CriarVoucher(campanha.Id, utilizado: true));

        var resultado = _validador.Validar(campanha, cliente, 50m, CriarCanal(), Inicio);

        Assert.False(resultado.Aprovado);
        Assert.Equal("LIMITE_USO_EXCEDIDO", Assert.Single(resultado.Motivos).Codigo);
    }

    [Fact]
    public void Nao_conta_vouchers_de_outras_campanhas_nem_nao_utilizados()
    {
        var campanha = CriarCampanha(Restricao(limiteUso: 1));
        var cliente = CriarCliente(
            CriarVoucher(Guid.NewGuid(), utilizado: true),
            CriarVoucher(campanha.Id, utilizado: false));

        var resultado = _validador.Validar(campanha, cliente, 50m, CriarCanal(), Inicio);

        Assert.True(resultado.Aprovado);
        Assert.Empty(resultado.Motivos);
    }

    [Fact]
    public void Fim_de_validade_sem_hora_vale_ate_o_fim_do_dia()
    {
        var fimSemHora = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
        var campanha = CriarCampanha(Restricao(inicio: Inicio, fim: fimSemHora));

        var noUltimoDia = _validador.Validar(campanha, CriarCliente(), 100m, CriarCanal(), fimSemHora.AddHours(15));
        var diaSeguinte = _validador.Validar(campanha, CriarCliente(), 100m, CriarCanal(), fimSemHora.AddDays(1));

        Assert.True(noUltimoDia.Aprovado);
        Assert.False(diaSeguinte.Aprovado);
    }

    [Theory]
    [InlineData(2026, 10, 31)]
    [InlineData(2026, 12, 1)]
    public void Rejeita_data_fora_da_validade(int ano, int mes, int dia)
    {
        var campanha = CriarCampanha(Restricao(inicio: Inicio, fim: Fim));
        var cliente = CriarCliente();

        var resultado = _validador.Validar(
            campanha,
            cliente,
            100m,
            CriarCanal(),
            new DateTime(ano, mes, dia, 0, 0, 0, DateTimeKind.Utc));

        Assert.False(resultado.Aprovado);
        Assert.Equal("FORA_DO_PERIODO_DE_VALIDADE", Assert.Single(resultado.Motivos).Codigo);
    }

    [Fact]
    public void Rejeita_canal_nao_permitido()
    {
        var permitido = CriarCanal("App");
        var outro = CriarCanal("Loja física");
        var campanha = CriarCampanha(restricao: null, permitido);
        var cliente = CriarCliente();

        var resultado = _validador.Validar(campanha, cliente, 100m, outro, Inicio);

        Assert.False(resultado.Aprovado);
        Assert.Equal("CANAL_NAO_PERMITIDO", Assert.Single(resultado.Motivos).Codigo);
    }

    [Fact]
    public void Aprova_quando_campanha_nao_tem_canais_configurados()
    {
        var campanha = CriarCampanha(restricao: null);
        var cliente = CriarCliente();

        var resultado = _validador.Validar(campanha, cliente, 100m, CriarCanal(), Inicio);

        Assert.True(resultado.Aprovado);
        Assert.Empty(resultado.Motivos);
    }

    [Fact]
    public void Aprova_quando_campanha_nao_tem_restricao()
    {
        var campanha = CriarCampanha(restricao: null);
        var cliente = CriarCliente();

        var resultado = _validador.Validar(campanha, cliente, 0m, CriarCanal(), Inicio);

        Assert.True(resultado.Aprovado);
        Assert.Empty(resultado.Motivos);
    }

    [Fact]
    public void Retorna_todos_os_motivos_quando_varias_restricoes_falham()
    {
        var permitido = CriarCanal("App");
        var outro = CriarCanal("Loja física");
        var campanha = CriarCampanha(
            Restricao(valorMinimo: 100m, limiteUso: 1, inicio: Inicio, fim: Fim),
            permitido);
        var cliente = CriarCliente(CriarVoucher(campanha.Id, utilizado: true));

        var resultado = _validador.Validar(campanha, cliente, 90m, outro, Fim.AddDays(1));

        Assert.False(resultado.Aprovado);
        Assert.Equal(4, resultado.Motivos.Count);
        Assert.Contains(resultado.Motivos, m => m.Codigo == "VALOR_MINIMO_NAO_ATENDIDO");
        Assert.Contains(resultado.Motivos, m => m.Codigo == "LIMITE_USO_EXCEDIDO");
        Assert.Contains(resultado.Motivos, m => m.Codigo == "FORA_DO_PERIODO_DE_VALIDADE");
        Assert.Contains(resultado.Motivos, m => m.Codigo == "CANAL_NAO_PERMITIDO");
    }

    private static Campanha CriarCampanha(RestricaoCampanha? restricao, params Canal[] canais)
    {
        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = "Campanha teste",
            Status = StatusCampanha.Ativa,
            Restricao = restricao
        };

        if (restricao is not null)
            restricao.CampanhaId = campanha.Id;

        foreach (var canal in canais)
            campanha.Canais.Add(new CampanhaCanal
            {
                CampanhaId = campanha.Id,
                CanalId = canal.Id,
                Canal = canal
            });

        return campanha;
    }

    private static RestricaoCampanha Restricao(
        decimal? valorMinimo = null,
        int? limiteUso = null,
        DateTime? inicio = null,
        DateTime? fim = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            ValorMinimo = valorMinimo,
            LimiteUsoCliente = limiteUso,
            DataInicioValidade = inicio,
            DataFimValidade = fim
        };

    private static Cliente CriarCliente(params Voucher[] vouchers)
    {
        var cliente = new Cliente
        {
            Id = Guid.NewGuid(),
            Nome = "Cliente teste"
        };

        foreach (var voucher in vouchers)
        {
            voucher.ClienteId = cliente.Id;
            cliente.Vouchers.Add(voucher);
        }

        return cliente;
    }

    private static Voucher CriarVoucher(Guid campanhaId, bool utilizado) =>
        new()
        {
            Id = Guid.NewGuid(),
            Codigo = Guid.NewGuid().ToString("N"),
            CampanhaId = campanhaId,
            Status = utilizado ? StatusVoucher.Utilizado : StatusVoucher.Disponivel,
            DataGeracao = Inicio,
            DataUtilizacao = utilizado ? Inicio.AddDays(9) : null
        };

    private static Canal CriarCanal(string nome = "App") =>
        new()
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Status = "Ativo",
            CreatedAt = Inicio
        };
}
