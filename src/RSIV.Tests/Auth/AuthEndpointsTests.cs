using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Auth;

public class AuthEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Senha = "senha-segura-123";
    private const string CookieAcesso = "access_token";
    private const string CookieRefresh = "refresh_token";

    [Fact]
    public async Task Login_grava_os_tokens_em_cookies_httponly_secure_e_samesite_strict()
    {
        var usuario = await SemearUsuarioAsync(ativo: true);

        var resposta = await Login(usuario.Email);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        foreach (var cookie in new[] { CookieDe(resposta, CookieAcesso), CookieDe(resposta, CookieRefresh) })
        {
            Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        }
        Assert.Contains("path=/api/v1/auth", CookieDe(resposta, CookieRefresh), StringComparison.OrdinalIgnoreCase);

        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(usuario.Email, corpo.GetProperty("usuario").GetProperty("email").GetString());
        Assert.False(corpo.TryGetProperty("token", out _), "O token de acesso não deve ir no corpo da resposta.");
    }

    [Fact]
    public async Task Usuario_inativo_nao_consegue_logar()
    {
        var usuario = await SemearUsuarioAsync(ativo: false);

        var resposta = await Login(usuario.Email);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("CREDENCIAIS_INVALIDAS", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Refresh_rotaciona_o_token_e_o_reuso_do_anterior_encerra_as_sessoes()
    {
        var usuario = await SemearUsuarioAsync(ativo: true);
        var login = await Login(usuario.Email);
        var refreshAntigo = ValorDoCookie(login, CookieRefresh);

        var renovado = await PostComCookieAsync("/api/v1/auth/refresh", CookieRefresh, refreshAntigo);
        Assert.Equal(HttpStatusCode.OK, renovado.StatusCode);
        var refreshNovo = ValorDoCookie(renovado, CookieRefresh);
        Assert.NotEqual(refreshAntigo, refreshNovo);

        var reuso = await PostComCookieAsync("/api/v1/auth/refresh", CookieRefresh, refreshAntigo);
        Assert.Equal(HttpStatusCode.Unauthorized, reuso.StatusCode);

        var novoRevogado = await PostComCookieAsync("/api/v1/auth/refresh", CookieRefresh, refreshNovo);
        Assert.Equal(HttpStatusCode.Unauthorized, novoRevogado.StatusCode);
    }

    [Fact]
    public async Task Refresh_sem_cookie_retorna_401()
    {
        var resposta = await factory.CreateClient().PostAsync("/api/v1/auth/refresh", null);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("SESSAO_AUSENTE", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Logout_revoga_o_refresh_token()
    {
        var usuario = await SemearUsuarioAsync(ativo: true);
        var login = await Login(usuario.Email);
        var refresh = ValorDoCookie(login, CookieRefresh);

        var logout = await PostComCookieAsync("/api/v1/auth/logout", CookieRefresh, refresh);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var tentativa = await PostComCookieAsync("/api/v1/auth/refresh", CookieRefresh, refresh);
        Assert.Equal(HttpStatusCode.Unauthorized, tentativa.StatusCode);
    }

    [Fact]
    public async Task Cookie_de_acesso_autentica_as_requisicoes()
    {
        var usuario = await SemearUsuarioAsync(ativo: true);
        var login = await Login(usuario.Email);

        var resposta = await GetComCookieAsync("/api/v1/auth/me", CookieAcesso, ValorDoCookie(login, CookieAcesso));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(usuario.Email, corpo.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Desativar_usuario_bloqueia_o_access_token_ja_emitido()
    {
        var usuario = await SemearUsuarioAsync(ativo: true);
        var login = await Login(usuario.Email);
        var acesso = ValorDoCookie(login, CookieAcesso);

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var registro = await db.Usuarios.FindAsync(usuario.Id);
            registro!.Ativo = false;
            await db.SaveChangesAsync();
        });

        var resposta = await GetComCookieAsync("/api/v1/auth/me", CookieAcesso, acesso);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    private async Task<Usuario> SemearUsuarioAsync(bool ativo)
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = "Teste Auth",
            Email = $"auth-{Guid.NewGuid():N}@rsiv.com",
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(Senha),
            Perfil = nameof(PerfilUsuario.Gestor),
            Ativo = ativo,
            CreatedAt = DateTime.UtcNow
        };

        await factory.ExecutarNoBancoAsync(db =>
        {
            db.Usuarios.Add(usuario);
            return db.SaveChangesAsync();
        });

        return usuario;
    }

    private async Task<HttpResponseMessage> Login(string email) =>
        await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { email, senha = Senha });

    private async Task<HttpResponseMessage> PostComCookieAsync(string caminho, string nome, string valor)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, caminho);
        request.Headers.Add("Cookie", $"{nome}={valor}");
        return await factory.CreateClient().SendAsync(request);
    }

    private async Task<HttpResponseMessage> GetComCookieAsync(string caminho, string nome, string valor)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, caminho);
        request.Headers.Add("Cookie", $"{nome}={valor}");
        return await factory.CreateClient().SendAsync(request);
    }

    private static string CookieDe(HttpResponseMessage resposta, string nome) =>
        resposta.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(nome + "=", StringComparison.Ordinal));

    private static string ValorDoCookie(HttpResponseMessage resposta, string nome) =>
        CookieDe(resposta, nome).Split(';')[0].Split('=', 2)[1];
}
