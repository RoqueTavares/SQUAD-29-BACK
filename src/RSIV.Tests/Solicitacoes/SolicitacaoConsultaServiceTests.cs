using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Solicitacoes;

public class SolicitacaoConsultaServiceTests
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"solicitacoes-{Guid.NewGuid()}")
        .Options);

    private SolicitacaoConsultaService Service => new(_db);

    [Fact]
    public async Task Gestor_lista_apenas_aguardando_analise_quando_o_status_nao_e_informado()
    {
        var gestor = Usuario("Gestor", "gestor@rsiv.com");
        var admin = Usuario("Administrador", "ana@rsiv.com");
        var pendente = await Solicitacao(admin, StatusCampanha.AguardandoAnalise, "Campanha pendente");
        await Solicitacao(admin, StatusCampanha.Aprovada, "Campanha aprovada");

        var resultado = await Service.ListarAsync(1, 10, status: null, gestorVeTodas: true, gestor.Id);

        var item = Assert.Single(resultado.Items);
        Assert.Equal(pendente.Id, item.Id);
        Assert.Equal("Campanha pendente", item.Nome);
        Assert.Equal(admin.Id, item.Administrador.Id);
    }

    [Fact]
    public async Task Administrador_so_ve_as_proprias_solicitacoes()
    {
        var ana = Usuario("Administrador", "ana@rsiv.com");
        var bruno = Usuario("Administrador", "bruno@rsiv.com");
        var daAna = await Solicitacao(ana, StatusCampanha.AguardandoAnalise, "Da Ana");
        await Solicitacao(bruno, StatusCampanha.AguardandoAnalise, "Do Bruno");

        var resultado = await Service.ListarAsync(1, 10, status: null, gestorVeTodas: false, ana.Id);

        Assert.Equal(daAna.Id, Assert.Single(resultado.Items).Id);
    }

    [Fact]
    public async Task Detalhe_traz_periodo_beneficio_regras_restricoes_limites_e_administrador()
    {
        var admin = Usuario("Administrador", "ana@rsiv.com");
        var solicitacao = await Solicitacao(admin, StatusCampanha.AguardandoAnalise, "Black Friday", comRestricao: true);

        var detalhe = await Service.ObterPorIdAsync(solicitacao.Id, gestorVeTodas: true, Guid.NewGuid());

        Assert.Equal("Black Friday", detalhe.Nome);
        Assert.Equal("Desconto", detalhe.Beneficio.Nome);
        Assert.Equal(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), detalhe.Periodo.DataInicio);
        Assert.Equal("Valor mínimo", Assert.Single(detalhe.Regras).Tipo);
        Assert.Equal(100m, detalhe.Restricoes!.ValorMinimo);
        Assert.Equal(2, detalhe.Limites!.LimiteUsoCliente);
        Assert.Equal(admin.Email, detalhe.Administrador.Email);
    }

    [Fact]
    public async Task Administrador_nao_detalha_solicitacao_de_outro()
    {
        var ana = Usuario("Administrador", "ana@rsiv.com");
        var bruno = Usuario("Administrador", "bruno@rsiv.com");
        var solicitacao = await Solicitacao(bruno, StatusCampanha.AguardandoAnalise, "Do Bruno");

        var erro = await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            Service.ObterPorIdAsync(solicitacao.Id, gestorVeTodas: false, ana.Id));

        Assert.Equal("SOLICITACAO_NAO_ENCONTRADA", Assert.Single(erro.Erros).Codigo);
    }

    private Usuario Usuario(string perfil, string email)
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = email,
            Email = email,
            SenhaHash = "hash",
            Perfil = perfil,
            CreatedAt = DateTime.UtcNow
        };
        _db.Usuarios.Add(usuario);
        return usuario;
    }

    private async Task<SolicitacaoPublicacao> Solicitacao(Usuario admin, string status, string nome, bool comRestricao = false)
    {
        var beneficio = new TipoBeneficio
        {
            Id = Guid.NewGuid(),
            Codigo = "DESC",
            Nome = "Desconto",
            CreatedAt = DateTime.UtcNow
        };
        var tipoRegra = new TipoRegra
        {
            Id = Guid.NewGuid(),
            Codigo = "VALOR_MIN",
            Nome = "Valor mínimo",
            CreatedAt = DateTime.UtcNow
        };
        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Descricao = "Descrição da campanha",
            DataInicio = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            DataFim = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc),
            Status = status,
            TipoBeneficio = beneficio,
            CreatedAt = DateTime.UtcNow,
            Regras =
            [
                new CampanhaRegra
                {
                    Id = Guid.NewGuid(),
                    TipoRegra = tipoRegra,
                    Descricao = "Compra a partir de 100",
                    Valor = 100m,
                    CreatedAt = DateTime.UtcNow
                }
            ]
        };
        if (comRestricao)
        {
            campanha.Restricao = new RestricaoCampanha
            {
                Id = Guid.NewGuid(),
                ValorMinimo = 100m,
                LimiteUsoCliente = 2,
                DataInicioValidade = campanha.DataInicio,
                DataFimValidade = campanha.DataFim
            };
        }

        var solicitacao = new SolicitacaoPublicacao
        {
            Id = Guid.NewGuid(),
            Campanha = campanha,
            Solicitante = admin,
            Status = status,
            DataSolicitacao = DateTime.UtcNow
        };
        _db.SolicitacoesPublicacao.Add(solicitacao);
        await _db.SaveChangesAsync();
        return solicitacao;
    }
}
