using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Api.Seguranca;
using RSIV.Application.Seguranca;
using RSIV.Domain.Comum;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Seguranca;

public class ApiKeyAuthenticationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string CaminhoAplicacao = "/api/teste/autenticacao/aplicacao";
    private const string CaminhoAdministrador = "/api/teste/autenticacao/administrador";

    [Fact]
    public async Task Sem_chave_retorna_401_no_formato_padrao()
    {
        var resposta = await factory.CreateClient().GetAsync(CaminhoAplicacao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("NAO_AUTENTICADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Chave_invalida_retorna_401_no_formato_padrao()
    {
        var resposta = await ComChave($"chave-invalida-{Guid.NewGuid():N}").GetAsync(CaminhoAplicacao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("NAO_AUTENTICADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Chave_valida_autentica_com_papel_de_aplicacao()
    {
        var chave = await SemearChaveAsync();

        var resposta = await ComChave(chave).GetAsync(CaminhoAplicacao);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Sistema de testes", corpo.GetProperty("nome").GetString());
        Assert.Equal(ApiKeyAuthenticationHandler.PerfilAplicacao, corpo.GetProperty("papel").GetString());
    }

    [Fact]
    public async Task Chave_inativa_retorna_401()
    {
        var chave = await SemearChaveAsync(ativo: false);

        var resposta = await ComChave(chave).GetAsync(CaminhoAplicacao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Chave_de_aplicacao_nao_acessa_rota_de_administrador()
    {
        var chave = await SemearChaveAsync();

        var resposta = await ComChave(chave).GetAsync(CaminhoAdministrador);

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        Assert.Equal("ACESSO_NEGADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Jwt_continua_funcionando_na_rota_de_administrador()
    {
        var resposta = await factory.CriarClienteAutenticado("Administrador").GetAsync(CaminhoAdministrador);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Chave_nunca_aparece_nos_logs()
    {
        var chaveInvalida = $"chave-invalida-{Guid.NewGuid():N}";
        var chaveValida = await SemearChaveAsync();

        await ComChave(chaveInvalida).GetAsync(CaminhoAplicacao);
        await ComChave(chaveValida).GetAsync(CaminhoAplicacao);

        Assert.DoesNotContain(factory.Logs, log => log.Contains(chaveInvalida, StringComparison.Ordinal));
        Assert.DoesNotContain(factory.Logs, log => log.Contains(chaveValida, StringComparison.Ordinal));
    }

    private async Task<string> SemearChaveAsync(bool ativo = true)
    {
        var chave = $"chave-teste-{Guid.NewGuid():N}-{Guid.NewGuid():N}";
        var registro = new ChaveApi
        {
            Id = Guid.NewGuid(),
            Nome = "Sistema de testes",
            Hash = ChaveApiHasher.Hash(chave),
            Ativo = ativo,
            CreatedAt = DateTime.UtcNow
        };

        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.ChavesApi.Add(registro);
            await db.SaveChangesAsync();
        });

        return chave;
    }

    private HttpClient ComChave(string chave)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyAuthenticationHandler.Cabecalho, chave);
        return client;
    }
}
