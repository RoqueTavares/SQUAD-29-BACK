using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Regras;

public class CampanhaRegrasEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Sem_token_retorna_401()
    {
        var resposta = await factory.CreateClient().GetAsync($"/api/v1/campanhas/{Guid.NewGuid()}/regras");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("NAO_AUTENTICADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Adiciona_e_lista_regra_de_valor_minimo()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado("Administrador");

        var criar = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras", new
        {
            tipo = "VALOR_MINIMO",
            descricao = "Gasto mínimo",
            valor = 150.00m
        });

        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);
        var criada = await criar.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("VALOR_MINIMO", criada.GetProperty("tipo").GetString());
        Assert.Equal(150.00m, criada.GetProperty("valor").GetDecimal());

        var lista = await client.GetFromJsonAsync<JsonElement>($"/api/v1/campanhas/{campanhaId}/regras");
        Assert.Equal(1, lista.GetArrayLength());
        Assert.Equal("VALOR_MINIMO", lista[0].GetProperty("tipo").GetString());
    }

    [Fact]
    public async Task Adiciona_regra_de_item_especifico_persiste_produtos()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado("Administrador");
        var produtoA = Guid.NewGuid();
        var produtoB = Guid.NewGuid();

        var criar = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras", new
        {
            tipo = "ITEM_ESPECIFICO",
            produtoIds = new[] { produtoA, produtoB }
        });

        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);

        var lista = await client.GetFromJsonAsync<JsonElement>($"/api/v1/campanhas/{campanhaId}/regras");
        var produtos = lista[0].GetProperty("produtoIds").EnumerateArray().Select(p => p.GetGuid()).ToList();
        Assert.Contains(produtoA, produtos);
        Assert.Contains(produtoB, produtos);
    }

    [Fact]
    public async Task Adiciona_regra_de_categoria_persiste_categorias()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado("Administrador");
        var categoria = Guid.NewGuid();

        var criar = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras", new
        {
            tipo = "CATEGORIA",
            categoriaIds = new[] { categoria }
        });

        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);

        var lista = await client.GetFromJsonAsync<JsonElement>($"/api/v1/campanhas/{campanhaId}/regras");
        var categorias = lista[0].GetProperty("categoriaIds").EnumerateArray().Select(c => c.GetGuid()).ToList();
        Assert.Contains(categoria, categorias);
    }

    [Theory]
    [InlineData("VALOR_MINIMO", "valor")]
    [InlineData("ITEM_ESPECIFICO", "produtoIds")]
    [InlineData("CATEGORIA", "categoriaIds")]
    public async Task Parametros_invalidos_retornam_400(string tipo, string campo)
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado("Administrador");

        var resposta = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras", new
        {
            tipo,
            valor = 0m,
            produtoIds = Array.Empty<Guid>(),
            categoriaIds = Array.Empty<Guid>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = await RespostaErro.LerErrosAsync(resposta);
        Assert.Contains(erros, e => e.Campo() == campo);
    }

    [Fact]
    public async Task Tipo_desconhecido_retorna_400()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado("Administrador");

        var resposta = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras", new
        {
            tipo = "BONUS_ANIVERSARIO",
            valor = 10m
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("TIPO_REGRA_INVALIDO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Atualiza_regra_existente()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado("Administrador");

        var criar = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras",
            new { tipo = "VALOR_MINIMO", valor = 100m });
        var regraId = (await criar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var atualizar = await client.PutAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras/{regraId}",
            new { tipo = "VALOR_MINIMO", valor = 250m });

        Assert.Equal(HttpStatusCode.OK, atualizar.StatusCode);
        var atualizada = await atualizar.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(250m, atualizada.GetProperty("valor").GetDecimal());
    }

    [Fact]
    public async Task Edicao_bloqueada_apos_publicacao_retorna_409()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Ativa);
        var client = factory.CriarClienteAutenticado("Administrador");

        var resposta = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras",
            new { tipo = "VALOR_MINIMO", valor = 100m });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("REGRA_NAO_EDITAVEL", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Aplicacao_nao_pode_alterar_regras_de_campanha()
    {
        var campanhaId = await CriarCampanha(StatusCampanha.Rascunho);
        var client = factory.CriarClienteAutenticado(Perfis.Aplicacao);

        var resposta = await client.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/regras",
            new { tipo = "VALOR_MINIMO", valor = 100m });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Campanha_inexistente_retorna_404()
    {
        var client = factory.CriarClienteAutenticado("Administrador");

        var resposta = await client.PostAsJsonAsync($"/api/v1/campanhas/{Guid.NewGuid()}/regras",
            new { tipo = "VALOR_MINIMO", valor = 100m });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("CAMPANHA_NAO_ENCONTRADA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    private async Task<Guid> CriarCampanha(string status)
    {
        var id = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            await GarantirTiposRegraAsync(db);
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

    private static async Task GarantirTiposRegraAsync(RSIV.Infrastructure.Data.AppDbContext db)
    {
        foreach (var codigo in TipoRegraCodigo.Todos)
            if (!db.TiposRegra.Any(t => t.Codigo == codigo))
                db.TiposRegra.Add(new TipoRegra
                {
                    Id = Guid.NewGuid(),
                    Codigo = codigo,
                    Nome = codigo,
                    CreatedAt = DateTime.UtcNow
                });
        await db.SaveChangesAsync();
    }
}
