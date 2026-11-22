using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RSIV.Api.Seguranca;
using RSIV.Application.Clientes.DTOs;
using RSIV.Application.Seguranca;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Tenancy;

// Multi-tenancy (banco único + tenant_id): um tenant nunca enxerga nem altera dados de outro.
public class TenantIsolamentoTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // ---------- HTTP: o tenant vem do token / da chave de API ----------

    [Fact]
    public async Task Cliente_de_outro_tenant_nao_e_visivel_por_id_nem_por_cpf()
    {
        var outro = await factory.CriarTenantAsync($"outro-{Guid.NewGuid():N}");
        var clienteId = await SemearClienteAsync(outro, "52998224725");

        var doOutroTenant = factory.CriarClienteAutenticado("Administrador", tenantId: outro);
        var doTenantPadrao = factory.CriarClienteAutenticado("Administrador");

        Assert.Equal(HttpStatusCode.OK, (await doOutroTenant.GetAsync($"/api/v1/clientes/{clienteId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await doTenantPadrao.GetAsync($"/api/v1/clientes/{clienteId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await doTenantPadrao.GetAsync("/api/v1/clientes?cpf=52998224725")).StatusCode);
    }

    [Fact]
    public async Task Mesmo_cpf_gera_um_cliente_por_tenant_e_reutiliza_o_existente_dentro_do_tenant()
    {
        var outro = await factory.CriarTenantAsync($"outro-{Guid.NewGuid():N}");
        var a = factory.CriarClienteAutenticado("Administrador");
        var b = factory.CriarClienteAutenticado("Administrador", tenantId: outro);
        var pedido = new CriarClienteRequest("11144477735", "Cliente Compartilhado");

        // POST /clientes é um upsert por CPF, e o CPF é único por tenant (não globalmente).
        var emA = await a.PostAsJsonAsync("/api/v1/clientes", pedido);
        var emB = await b.PostAsJsonAsync("/api/v1/clientes", pedido);
        var emAOutraVez = await a.PostAsJsonAsync("/api/v1/clientes", pedido);

        Assert.Equal(HttpStatusCode.Created, emA.StatusCode);
        Assert.Equal(HttpStatusCode.Created, emB.StatusCode);
        Assert.Equal(HttpStatusCode.OK, emAOutraVez.StatusCode);
        var idA = (await emA.Content.ReadFromJsonAsync<ClienteResponse>())!.Id;
        Assert.NotEqual(idA, (await emB.Content.ReadFromJsonAsync<ClienteResponse>())!.Id);
        Assert.Equal(idA, (await emAOutraVez.Content.ReadFromJsonAsync<ClienteResponse>())!.Id);
    }

    [Fact]
    public async Task Token_sem_claim_de_tenant_e_rejeitado()
    {
        var client = factory.CriarClienteComTenantNoToken("Administrador", tenantNoToken: null);

        var resposta = await client.GetAsync($"/api/v1/clientes/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Token_com_tenant_diferente_do_tenant_do_usuario_e_rejeitado()
    {
        var outro = await factory.CriarTenantAsync($"outro-{Guid.NewGuid():N}");
        // O usuário existe no tenant padrão, mas o token afirma outro tenant: sob o filtro ele não existe.
        var client = factory.CriarClienteComTenantNoToken("Administrador", tenantNoToken: outro);

        var resposta = await client.GetAsync($"/api/v1/clientes/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Tenant_suspenso_perde_o_acesso_na_hora()
    {
        var suspenso = await factory.CriarTenantAsync($"suspenso-{Guid.NewGuid():N}");
        var client = factory.CriarClienteAutenticado("Administrador", tenantId: suspenso);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/clientes/{Guid.NewGuid()}")).StatusCode);

        await factory.DefinirTenantAtivoAsync(suspenso, ativo: false);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/v1/clientes/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Chave_de_api_enxerga_somente_os_dados_do_proprio_tenant()
    {
        var outro = await factory.CriarTenantAsync($"outro-{Guid.NewGuid():N}");
        var clientePadrao = await SemearClienteAsync(ApiFactory.TenantId, "39053344705");
        var clienteOutro = await SemearClienteAsync(outro, "86288366757");
        var chave = await SemearChaveAsync(outro);

        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add(ApiKeyAuthenticationHandler.Cabecalho, chave);

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync($"/api/v1/clientes/{clienteOutro}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/v1/clientes/{clientePadrao}")).StatusCode);
    }

    [Fact]
    public async Task Chave_de_api_de_tenant_suspenso_e_rejeitada()
    {
        var suspenso = await factory.CriarTenantAsync($"suspenso-{Guid.NewGuid():N}");
        var chave = await SemearChaveAsync(suspenso);
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add(ApiKeyAuthenticationHandler.Cabecalho, chave);
        Assert.NotEqual(HttpStatusCode.Unauthorized, (await http.GetAsync($"/api/v1/clientes/{Guid.NewGuid()}")).StatusCode);

        await factory.DefinirTenantAtivoAsync(suspenso, ativo: false);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync($"/api/v1/clientes/{Guid.NewGuid()}")).StatusCode);
    }

    // ---------- AppDbContext: filtro global e carimbo do tenant ----------

    [Fact]
    public async Task Consulta_ve_apenas_o_proprio_tenant()
    {
        var (a, b, nome) = NovoParDeTenants();
        await using var dbA = NovoBanco(nome, a);
        await using var dbB = NovoBanco(nome, b);
        dbA.Clientes.Add(new Cliente { Id = Guid.NewGuid(), Cpf = "1", Nome = "A", CreatedAt = DateTime.UtcNow });
        dbB.Clientes.Add(new Cliente { Id = Guid.NewGuid(), Cpf = "2", Nome = "B", CreatedAt = DateTime.UtcNow });
        await dbA.SaveChangesAsync();
        await dbB.SaveChangesAsync();

        Assert.Equal("A", Assert.Single(await dbA.Clientes.ToListAsync()).Nome);
        Assert.Equal("B", Assert.Single(await dbB.Clientes.ToListAsync()).Nome);
    }

    [Fact]
    public async Task Sem_tenant_e_fora_do_modo_sistema_a_consulta_falha_fechada()
    {
        var (a, _, nome) = NovoParDeTenants();
        await using var dbA = NovoBanco(nome, a);
        dbA.Clientes.Add(new Cliente { Id = Guid.NewGuid(), Cpf = "1", Nome = "A", CreatedAt = DateTime.UtcNow });
        await dbA.SaveChangesAsync();

        await using var semTenant = NovoBanco(nome, new TenantContext());
        await using var sistema = NovoBanco(nome, TenantSistema());

        Assert.Empty(await semTenant.Clientes.ToListAsync());
        Assert.Single(await sistema.Clientes.ToListAsync());
    }

    [Fact]
    public async Task Gravacao_sem_tenant_definido_e_rejeitada()
    {
        var (_, _, nome) = NovoParDeTenants();
        await using var semTenant = NovoBanco(nome, new TenantContext());
        semTenant.Clientes.Add(new Cliente { Id = Guid.NewGuid(), Cpf = "1", Nome = "X", CreatedAt = DateTime.UtcNow });

        await Assert.ThrowsAsync<InvalidOperationException>(() => semTenant.SaveChangesAsync());
    }

    [Fact]
    public async Task Gravacao_em_outro_tenant_e_rejeitada()
    {
        var (a, b, nome) = NovoParDeTenants();
        await using var dbA = NovoBanco(nome, a);
        dbA.Clientes.Add(new Cliente { Id = Guid.NewGuid(), TenantId = b.TenantId!.Value, Cpf = "1", Nome = "X", CreatedAt = DateTime.UtcNow });

        await Assert.ThrowsAsync<InvalidOperationException>(() => dbA.SaveChangesAsync());
    }

    [Fact]
    public async Task Tenant_de_uma_linha_existente_nao_pode_ser_alterado()
    {
        var (a, b, nome) = NovoParDeTenants();
        await using var dbA = NovoBanco(nome, a);
        var cliente = new Cliente { Id = Guid.NewGuid(), Cpf = "1", Nome = "A", CreatedAt = DateTime.UtcNow };
        dbA.Clientes.Add(cliente);
        await dbA.SaveChangesAsync();

        cliente.TenantId = b.TenantId!.Value;

        await Assert.ThrowsAsync<InvalidOperationException>(() => dbA.SaveChangesAsync());
    }

    [Fact]
    public async Task Catalogos_globais_sao_compartilhados_entre_tenants()
    {
        var (a, b, nome) = NovoParDeTenants();
        await using var dbA = NovoBanco(nome, a);
        await using var dbB = NovoBanco(nome, b);
        dbA.TiposRegra.Add(new TipoRegra { Id = Guid.NewGuid(), Codigo = "GLOBAL", Nome = "Global", CreatedAt = DateTime.UtcNow });
        await dbA.SaveChangesAsync();

        Assert.Single(await dbB.TiposRegra.Where(t => t.Codigo == "GLOBAL").ToListAsync());
    }

    // ---------- helpers ----------

    private static (TenantContext A, TenantContext B, string Banco) NovoParDeTenants()
    {
        var a = new TenantContext();
        a.Definir(Guid.NewGuid());
        var b = new TenantContext();
        b.Definir(Guid.NewGuid());
        return (a, b, $"tenancy-{Guid.NewGuid()}");
    }

    private static TenantContext TenantSistema()
    {
        var tenant = new TenantContext();
        tenant.UsarSistema();
        return tenant;
    }

    // Vários contextos sobre o mesmo banco em memória, cada um com o seu tenant (como requisições distintas).
    private static AppDbContext NovoBanco(string nome, TenantContext tenant) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(nome)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options, tenant);

    private async Task<Guid> SemearClienteAsync(Guid tenantId, string cpf)
    {
        var id = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(tenantId, async db =>
        {
            db.Clientes.Add(new Cliente { Id = id, Cpf = cpf, Nome = $"Cliente {cpf}", CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        });
        return id;
    }

    private async Task<string> SemearChaveAsync(Guid tenantId)
    {
        var chave = $"chave-tenant-{Guid.NewGuid():N}-{Guid.NewGuid():N}";
        await factory.ExecutarNoBancoAsync(tenantId, async db =>
        {
            db.ChavesApi.Add(new ChaveApi
            {
                Id = Guid.NewGuid(),
                Nome = "Sistema de testes",
                Hash = ChaveApiHasher.Hash(chave),
                Ativo = true,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        return chave;
    }
}
