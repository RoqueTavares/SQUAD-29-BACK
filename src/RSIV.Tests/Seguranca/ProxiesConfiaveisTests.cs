using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RSIV.Api.Seguranca;

namespace RSIV.Tests.Seguranca;

public class ProxiesConfiaveisTests
{
    private static ForwardedHeadersOptions Resolver(Dictionary<string, string?> valores)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        var services = new ServiceCollection();
        services.AddProxiesConfiaveis(config);
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
    }

    [Fact]
    public void Sem_proxies_configurados_nao_registra_confianca_em_cabecalhos()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        var services = new ServiceCollection();

        services.AddProxiesConfiaveis(config);

        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IConfigureOptions<ForwardedHeadersOptions>));
    }

    [Fact]
    public void Com_proxy_configurado_confia_somente_nele()
    {
        var opcoes = Resolver(new Dictionary<string, string?>
        {
            ["Proxy:Confiaveis:0"] = "10.0.0.5"
        });

        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, opcoes.ForwardedHeaders);
        Assert.Equal(1, opcoes.ForwardLimit);
        Assert.Single(opcoes.KnownProxies);
        Assert.Contains(IPAddress.Parse("10.0.0.5"), opcoes.KnownProxies);
        Assert.Empty(opcoes.KnownNetworks);
    }
}
