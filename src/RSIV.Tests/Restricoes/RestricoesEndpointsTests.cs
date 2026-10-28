using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Restricoes;

public class RestricoesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/v1/campanhas";

    [Fact]
    public async Task Sem_token_retorna_401()
    {
        var resposta = await factory.CreateClient().GetAsync($"{Rota}/{Guid.NewGuid()}/restricoes");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("NAO_AUTENTICADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Cria_e_consulta_restricao_com_canais()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var (canalApp, canalLoja) = await CriarCanais("App", "Loja física");
        var client = factory.CriarClienteAutenticado("Administrador");

        var criar = await client.PostAsJsonAsync($"{Rota}/{campanhaId}/restricoes", new
        {
            valorMinimo = 100m,
            limiteUsoCliente = 2,
            dataInicioValidade = "2026-11-01T00:00:00Z",
            dataFimValidade = "2026-11-30T00:00:00Z",
            canais = new[] { canalApp, canalLoja }
        });

        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);
        var criada = await criar.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(100m, criada.GetProperty("valorMinimo").GetDecimal());
        Assert.Equal(2, criada.GetProperty("canais").GetArrayLength());

        var consultar = await client.GetAsync($"{Rota}/{campanhaId}/restricoes");
        Assert.Equal(HttpStatusCode.OK, consultar.StatusCode);

        var consultada = await consultar.Content.ReadFromJsonAsync<JsonElement>();
        var canais = consultada.GetProperty("canais").EnumerateArray()
            .Select(c => c.GetProperty("id").GetGuid())
            .ToList();
        Assert.Contains(canalApp, canais);
        Assert.Contains(canalLoja, canais);
    }

    [Fact]
    public async Task Payload_invalido_retorna_400_no_padrao()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado("Administrador");

        var resposta = await client.PostAsJsonAsync($"{Rota}/{campanhaId}/restricoes", new
        {
            valorMinimo = -1m,
            limiteUsoCliente = 0,
            dataInicioValidade = "2026-11-30T00:00:00Z",
            dataFimValidade = "2026-11-01T00:00:00Z",
            canais = new[] { Guid.NewGuid() }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var erros = await RespostaErro.LerErrosAsync(resposta);
        Assert.Contains(erros, e => e.Codigo() == "VALOR_MINIMO_INVALIDO" && e.Campo() == "valorMinimo");
        Assert.Contains(erros, e => e.Codigo() == "LIMITE_USO_INVALIDO" && e.Campo() == "limiteUsoCliente");
        Assert.Contains(erros, e => e.Codigo() == "PERIODO_INVALIDO" && e.Campo() == "dataFimValidade");
        Assert.Contains(erros, e => e.Codigo() == "CANAL_NAO_ENCONTRADO" && e.Campo() == "canais");
    }

    [Fact]
    public async Task Edicao_bloqueada_depois_de_publicada_retorna_409()
    {
        var campanhaId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.Campanhas.Add(new Campanha
            {
                Id = campanhaId,
                Nome = "Publicada",
                DataInicio = DateTime.UtcNow,
                DataFim = DateTime.UtcNow.AddDays(10),
                Status = StatusCampanha.Ativa,
                CreatedAt = DateTime.UtcNow,
                Restricao = new RestricaoCampanha
                {
                    Id = Guid.NewGuid(),
                    CampanhaId = campanhaId,
                    ValorMinimo = 10m
                }
            });
            await db.SaveChangesAsync();
        });
        var client = factory.CriarClienteAutenticado("Administrador");

        var resposta = await client.PutAsJsonAsync($"{Rota}/{campanhaId}/restricoes", new
        {
            valorMinimo = 20m,
            limiteUsoCliente = 1
        });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("RESTRICAO_NAO_EDITAVEL", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    private async Task<Guid> CriarCampanha(string status)
    {
        var id = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.Campanhas.Add(new Campanha
            {
                Id = id,
                Nome = $"Campanha {id:N}",
                DataInicio = DateTime.UtcNow,
                DataFim = DateTime.UtcNow.AddDays(10),
                Status = status,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        return id;
    }

    private async Task<(Guid App, Guid Loja)> CriarCanais(string nomeApp, string nomeLoja)
    {
        var appId = Guid.NewGuid();
        var lojaId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.Canais.AddRange(
                new Canal { Id = appId, Nome = nomeApp, Status = "Ativo", CreatedAt = DateTime.UtcNow },
                new Canal { Id = lojaId, Nome = nomeLoja, Status = "Ativo", CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        });
        return (appId, lojaId);
    }
}
