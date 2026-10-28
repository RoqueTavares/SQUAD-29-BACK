using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Restricoes;

public class RestricaoCampanhaServiceTests
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"restricoes-{Guid.NewGuid()}")
        .Options);

    private RestricaoCampanhaService Service => new(_db);

    [Fact]
    public async Task Cria_restricao_com_canais_e_retorna_os_canais()
    {
        var campanha = await CriarCampanha(StatusCampanha.Rascunho);
        var canalLoja = CriarCanal("Loja física");
        var canalApp = CriarCanal("App");
        await _db.SaveChangesAsync();

        var response = await Service.CriarAsync(campanha.Id, new SalvarRestricaoRequest(
            ValorMinimo: 100m,
            LimiteUsoCliente: 2,
            DataInicioValidade: Data(1),
            DataFimValidade: Data(30),
            Canais: [canalLoja.Id, canalApp.Id]));

        Assert.Equal(campanha.Id, response.CampanhaId);
        Assert.Equal(100m, response.ValorMinimo);
        Assert.Equal(2, response.LimiteUsoCliente);
        Assert.Equal(Data(1), response.DataInicioValidade);
        Assert.Equal(Data(30), response.DataFimValidade);
        Assert.Equal(2, response.Canais.Count);
        Assert.Contains(response.Canais, c => c.Id == canalLoja.Id && c.Nome == "Loja física");
        Assert.Contains(response.Canais, c => c.Id == canalApp.Id && c.Nome == "App");

        var restricao = await _db.RestricoesCampanha.SingleAsync(r => r.CampanhaId == campanha.Id);
        Assert.Equal(100m, restricao.ValorMinimo);
        Assert.Equal(2, await _db.CampanhasCanais.CountAsync(cc => cc.CampanhaId == campanha.Id));
    }

    [Fact]
    public async Task Cria_restricao_sem_informar_canais_mantem_os_canais_da_campanha()
    {
        var campanha = await CriarCampanha(StatusCampanha.AguardandoAnalise);
        var canal = CriarCanal("App");
        _db.CampanhasCanais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = canal.Id });
        await _db.SaveChangesAsync();

        var response = await Service.CriarAsync(campanha.Id, new SalvarRestricaoRequest(
            ValorMinimo: 50m,
            LimiteUsoCliente: 1,
            DataInicioValidade: null,
            DataFimValidade: null,
            Canais: null));

        Assert.Equal(canal.Id, Assert.Single(response.Canais).Id);
    }

    [Fact]
    public async Task Rejeita_valores_invalidos_e_canais_inexistentes()
    {
        var campanha = await CriarCampanha(StatusCampanha.Rascunho);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            Service.CriarAsync(campanha.Id, new SalvarRestricaoRequest(
                ValorMinimo: -1m,
                LimiteUsoCliente: 0,
                DataInicioValidade: Data(30),
                DataFimValidade: Data(1),
                Canais: [Guid.NewGuid()])));

        Assert.Collection(erro.Erros,
            e => Assert.Equal(("valorMinimo", "VALOR_MINIMO_INVALIDO"), (e.Campo, e.Codigo)),
            e => Assert.Equal(("limiteUsoCliente", "LIMITE_USO_INVALIDO"), (e.Campo, e.Codigo)),
            e => Assert.Equal(("dataFimValidade", "PERIODO_INVALIDO"), (e.Campo, e.Codigo)),
            e => Assert.Equal(("canais", "CANAL_NAO_ENCONTRADO"), (e.Campo, e.Codigo)));
        Assert.False(await _db.RestricoesCampanha.AnyAsync());
    }

    [Fact]
    public async Task Atualiza_restricao_antes_da_publicacao()
    {
        var campanha = await CriarCampanha(StatusCampanha.Aprovada);
        var canal = CriarCanal("App");
        _db.RestricoesCampanha.Add(new RestricaoCampanha
        {
            Id = Guid.NewGuid(),
            CampanhaId = campanha.Id,
            ValorMinimo = 10m
        });
        _db.CampanhasCanais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = canal.Id });
        await _db.SaveChangesAsync();

        var response = await Service.AtualizarAsync(campanha.Id, new SalvarRestricaoRequest(
            ValorMinimo: 200m,
            LimiteUsoCliente: 3,
            DataInicioValidade: Data(1),
            DataFimValidade: Data(20),
            Canais: []));

        Assert.Equal(200m, response.ValorMinimo);
        Assert.Equal(3, response.LimiteUsoCliente);
        Assert.Empty(response.Canais);
        Assert.False(await _db.CampanhasCanais.AnyAsync(cc => cc.CampanhaId == campanha.Id));
    }

    [Fact]
    public async Task Bloqueia_edicao_quando_campanha_esta_ativa()
    {
        var campanha = await CriarCampanha(StatusCampanha.Ativa);
        _db.RestricoesCampanha.Add(new RestricaoCampanha
        {
            Id = Guid.NewGuid(),
            CampanhaId = campanha.Id
        });
        await _db.SaveChangesAsync();

        var erro = await Assert.ThrowsAsync<ConflitoException>(() =>
            Service.AtualizarAsync(campanha.Id, new SalvarRestricaoRequest(20m, 1, null, null, null)));

        Assert.Equal("RESTRICAO_NAO_EDITAVEL", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Bloqueia_edicao_quando_data_de_publicacao_esta_preenchida()
    {
        var campanha = await CriarCampanha(StatusCampanha.Rascunho);
        campanha.DataPublicacao = DateTime.UtcNow;
        _db.RestricoesCampanha.Add(new RestricaoCampanha
        {
            Id = Guid.NewGuid(),
            CampanhaId = campanha.Id
        });
        await _db.SaveChangesAsync();

        var erro = await Assert.ThrowsAsync<ConflitoException>(() =>
            Service.AtualizarAsync(campanha.Id, new SalvarRestricaoRequest(20m, 1, null, null, null)));

        Assert.Equal("RESTRICAO_NAO_EDITAVEL", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Recusa_criar_restricao_duplicada()
    {
        var campanha = await CriarCampanha(StatusCampanha.Rascunho);
        _db.RestricoesCampanha.Add(new RestricaoCampanha
        {
            Id = Guid.NewGuid(),
            CampanhaId = campanha.Id
        });
        await _db.SaveChangesAsync();

        var erro = await Assert.ThrowsAsync<ConflitoException>(() =>
            Service.CriarAsync(campanha.Id, new SalvarRestricaoRequest(10m, 1, null, null, null)));

        Assert.Equal("RESTRICAO_JA_EXISTE", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Retorna_nao_encontrado_quando_campanha_ou_restricao_nao_existe()
    {
        var campanha = await CriarCampanha(StatusCampanha.Rascunho);

        var semCampanha = await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            Service.ObterAsync(Guid.NewGuid()));
        Assert.Equal("CAMPANHA_NAO_ENCONTRADA", Assert.Single(semCampanha.Erros).Codigo);

        var semRestricao = await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            Service.ObterAsync(campanha.Id));
        Assert.Equal("RESTRICAO_NAO_ENCONTRADA", Assert.Single(semRestricao.Erros).Codigo);
    }

    private async Task<Campanha> CriarCampanha(string status)
    {
        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = $"Campanha {status}",
            DataInicio = Data(1),
            DataFim = Data(30),
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        _db.Campanhas.Add(campanha);
        await _db.SaveChangesAsync();
        return campanha;
    }

    private Canal CriarCanal(string nome)
    {
        var canal = new Canal
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Status = "Ativo",
            CreatedAt = DateTime.UtcNow
        };
        _db.Canais.Add(canal);
        return canal;
    }

    private static DateTime Data(int dia) =>
        new(2026, 11, dia, 0, 0, 0, DateTimeKind.Utc);
}
