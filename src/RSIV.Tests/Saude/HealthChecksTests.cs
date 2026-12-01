using System.Net;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Saude;

public class HealthChecksTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Live_responde_200_sem_autenticacao()
    {
        var resposta = await factory.CreateClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Ready_responde_200_quando_o_banco_esta_acessivel()
    {
        var resposta = await factory.CreateClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }
}
