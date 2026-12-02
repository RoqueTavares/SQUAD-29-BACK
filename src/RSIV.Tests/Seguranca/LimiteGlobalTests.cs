using System.Net;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Seguranca;

public class LimiteGlobalTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Requisicoes_acima_do_limite_global_recebem_429()
    {
        using var fabrica = factory.WithWebHostBuilder(b => b.UseSetting("RateLimit:RequisicoesGlobaisPorMinuto", "3"));
        var cliente = fabrica.CreateClient();

        // Rota anônima: a resposta é 401 (autorização), mas cada chamada já consome o limite global.
        for (var i = 0; i < 3; i++)
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await cliente.GetAsync("/api/v1/campanhas")).StatusCode);

        var excedida = await cliente.GetAsync("/api/v1/campanhas");

        Assert.Equal(HttpStatusCode.TooManyRequests, excedida.StatusCode);
    }
}
