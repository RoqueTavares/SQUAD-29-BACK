using System.Net;
using System.Net.Http.Json;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Enums;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Errors;

public class RespostasDeErroHttpTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Requisicao_sem_token_retorna_401_no_formato_padrao()
    {
        var resposta = await factory.CreateClient().GetAsync("/api/v1/campanhas");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("NAO_AUTENTICADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Login_com_credenciais_invalidas_retorna_401_no_formato_padrao()
    {
        var resposta = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/login", new { email = "ninguem@rsiv.com", senha = "qualquer" });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("CREDENCIAIS_INVALIDAS", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Recurso_inexistente_retorna_404_no_formato_padrao()
    {
        var client = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));

        var resposta = await client.GetAsync($"/api/v1/campanhas/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("CAMPANHA_NAO_ENCONTRADA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Payload_invalido_retorna_400_apontando_o_campo()
    {
        var client = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));

        var resposta = await client.PostAsJsonAsync("/api/v1/campanhas", new { nome = "Black Friday", dataInicio = "nao-e-data" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = await RespostaErro.LerErrosAsync(resposta);
        Assert.All(erros, e => Assert.Equal("CAMPO_INVALIDO", e.Codigo()));
        Assert.Contains(erros, e => e.Campo() == "dataInicio");
    }

    [Fact]
    public async Task Editar_campanha_ja_publicada_retorna_409_no_formato_padrao()
    {
        var id = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.Campanhas.Add(new Campanha { Id = id, Nome = "Ativa", Status = StatusCampanha.Ativa });
            await db.SaveChangesAsync();
        });
        var client = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));

        var resposta = await client.PutAsJsonAsync($"/api/v1/campanhas/{id}", new { nome = "Novo nome" });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("CAMPANHA_NAO_EDITAVEL", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }
}
