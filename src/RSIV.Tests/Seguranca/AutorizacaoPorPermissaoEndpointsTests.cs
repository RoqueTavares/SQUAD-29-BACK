using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Seguranca;

public class AutorizacaoPorPermissaoEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("/api/v1/lojas")]
    [InlineData("/api/v1/canais")]
    [InlineData("/api/v1/tipos-beneficio")]
    [InlineData("/api/v1/tipos-regra")]
    public async Task Gestor_le_catalogos_usados_nos_formularios_de_campanha(string rota)
    {
        var gestor = factory.CriarClienteAutenticado("Gestor");

        Assert.Equal(HttpStatusCode.OK, (await gestor.GetAsync(rota)).StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/logs")]
    [InlineData("/api/v1/usuarios")]
    public async Task Gestor_nao_acessa_logs_nem_usuarios(string rota)
    {
        var gestor = factory.CriarClienteAutenticado("Gestor");

        Assert.Equal(HttpStatusCode.Forbidden, (await gestor.GetAsync(rota)).StatusCode);
    }

    [Fact]
    public async Task Gestor_nao_cria_loja()
    {
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.PostAsJsonAsync("/api/v1/lojas", new { });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Token_de_usuario_inexistente_e_rejeitado()
    {
        var client = factory.CreateClient();
        var config = factory.Services.GetRequiredService<IConfiguration>();
        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: [new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, "Administrador")],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/lojas")).StatusCode);
    }
}
