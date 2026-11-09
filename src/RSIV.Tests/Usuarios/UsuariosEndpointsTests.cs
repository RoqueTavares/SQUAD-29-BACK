using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Enums;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Usuarios;

public class UsuariosEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Administrador() => factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));

    private static object NovoUsuario(string email) => new
    {
        nome = "Carla Mendes",
        email,
        senha = "senha-segura-123",
        perfil = "Gestor"
    };

    [Fact]
    public async Task Sem_token_retorna_401()
    {
        var resposta = await factory.CreateClient().GetAsync("/api/v1/usuarios");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Gestor_nao_pode_gerenciar_usuarios()
    {
        var client = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor));

        var resposta = await client.GetAsync("/api/v1/usuarios");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        Assert.Equal("ACESSO_NEGADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Criar_retorna_201_com_location_e_sem_expor_a_senha()
    {
        var resposta = await Administrador().PostAsJsonAsync("/api/v1/usuarios", NovoUsuario("carla.201@rsiv.com"));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.NotNull(resposta.Headers.Location);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.Contains("\"perfil\":\"Gestor\"", corpo);
        Assert.DoesNotContain("senha", corpo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Criar_com_dados_invalidos_retorna_400_com_cada_campo()
    {
        var resposta = await Administrador().PostAsJsonAsync("/api/v1/usuarios",
            new { nome = "", email = "nao-e-email", senha = "123", perfil = "Gestor" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var campos = (await RespostaErro.LerErrosAsync(resposta)).Select(e => e.Campo()).ToHashSet();
        Assert.Superset(new HashSet<string?> { "nome", "email", "senha" }, campos);
    }

    [Fact]
    public async Task Criar_com_perfil_inexistente_retorna_400_no_campo_perfil()
    {
        var resposta = await Administrador().PostAsJsonAsync("/api/v1/usuarios",
            new { nome = "Fulano", email = "fulano@rsiv.com", senha = "senha-segura-123", perfil = "Inexistente" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(await RespostaErro.LerErrosAsync(resposta), e => e.Campo() == "perfil");
    }

    [Fact]
    public async Task Criar_com_email_repetido_retorna_409()
    {
        var client = Administrador();
        await client.PostAsJsonAsync("/api/v1/usuarios", NovoUsuario("repetido@rsiv.com"));

        var resposta = await client.PostAsJsonAsync("/api/v1/usuarios", NovoUsuario("Repetido@RSIV.com"));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("EMAIL_JA_CADASTRADO", erro.Codigo());
        Assert.Equal("email", erro.Campo());
    }

    [Fact]
    public async Task Ciclo_completo_de_criar_consultar_atualizar_e_excluir()
    {
        var client = Administrador();
        await client.PostAsJsonAsync("/api/v1/usuarios",
            new { nome = "Outro Admin", email = "outro.admin@rsiv.com", senha = "senha-segura-123", perfil = "Administrador" });

        var criado = await client.PostAsJsonAsync("/api/v1/usuarios", NovoUsuario("ciclo@rsiv.com"));
        var id = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var obtido = await client.GetAsync($"/api/v1/usuarios/{id}");
        Assert.Equal(HttpStatusCode.OK, obtido.StatusCode);

        var atualizado = await client.PutAsJsonAsync($"/api/v1/usuarios/{id}", new { perfil = "Administrador" });
        Assert.Equal(HttpStatusCode.OK, atualizado.StatusCode);
        Assert.Equal("Administrador",
            (await atualizado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("perfil").GetString());

        var excluido = await client.DeleteAsync($"/api/v1/usuarios/{id}");
        Assert.Equal(HttpStatusCode.NoContent, excluido.StatusCode);

        var depois = await client.GetAsync($"/api/v1/usuarios/{id}");
        Assert.Equal(HttpStatusCode.NotFound, depois.StatusCode);
        Assert.Equal("USUARIO_NAO_ENCONTRADO", Assert.Single(await RespostaErro.LerErrosAsync(depois)).Codigo());
    }

    [Fact]
    public async Task Administrador_nao_pode_excluir_a_si_mesmo()
    {
        var criado = await Administrador().PostAsJsonAsync("/api/v1/usuarios",
            new { nome = "Eu Mesmo", email = "eu.mesmo@rsiv.com", senha = "senha-segura-123", perfil = "Administrador" });
        var id = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var comoEleMesmo = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador), usuarioId: id);

        var resposta = await comoEleMesmo.DeleteAsync($"/api/v1/usuarios/{id}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("EXCLUSAO_PROPRIO_USUARIO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Usuario_criado_consegue_fazer_login_com_email_em_qualquer_caixa()
    {
        await Administrador().PostAsJsonAsync("/api/v1/usuarios", NovoUsuario("login@rsiv.com"));

        var resposta = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/login", new { email = "LOGIN@rsiv.com", senha = "senha-segura-123" });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("Gestor", (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("usuario").GetProperty("perfil").GetString());
    }
}
