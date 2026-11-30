using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using RSIV.Domain;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;

namespace RSIV.Tests.Infra;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _nomeBanco = $"rsiv-testes-{Guid.NewGuid()}";

    public ConcurrentQueue<string> Logs { get; } = new();

    // Tenant em que os clientes de teste e ExecutarNoBancoAsync operam (criado pelo seeder ao subir a API).
    public static readonly Guid TenantId = Tenant.PadraoId;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("RateLimit:TentativasPorMinuto", "1000");
        builder.UseSetting("RateLimit:RequisicoesGlobaisPorMinuto", "100000");
        builder.UseSetting("Jwt:Key", "chave-de-teste-apenas-para-testes-automatizados");
        builder.ConfigureLogging(logging => logging.AddProvider(new CapturingLoggerProvider(Logs)));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_nomeBanco));
            services.AddControllers().AddApplicationPart(typeof(EndpointDeTesteController).Assembly);
        });
    }

    public HttpClient CriarClienteAutenticado(string perfil, Guid? usuarioId = null, Guid? tenantId = null)
    {
        var client = CreateClient();
        var id = usuarioId ?? Guid.NewGuid();
        var tenant = tenantId ?? TenantId;
        GarantirUsuario(perfil, id, tenantId: tenant);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GerarToken(perfil, id, tenant));
        return client;
    }

    // Cliente cujo token carrega um tenant diferente do tenant real do usuário (ou nenhum, com null).
    public HttpClient CriarClienteComTenantNoToken(string perfil, Guid? tenantNoToken)
    {
        var client = CreateClient();
        var id = Guid.NewGuid();
        GarantirUsuario(perfil, id, tenantId: TenantId);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GerarToken(perfil, id, tenantNoToken));
        return client;
    }

    // Ativa ou suspende um tenant.
    public async Task DefinirTenantAtivoAsync(Guid tenantId, bool ativo)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = await db.Tenants.SingleAsync(t => t.Id == tenantId);
        tenant.Ativo = ativo;
        await db.SaveChangesAsync();
    }

    // Cria (se preciso) outro tenant, para testes de isolamento.
    public async Task<Guid> CriarTenantAsync(string slug)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var existente = await db.Tenants.FirstOrDefaultAsync(t => t.Slug == slug);
        if (existente is not null) return existente.Id;

        var tenant = new Tenant { Id = Guid.NewGuid(), Nome = slug, Slug = slug, Ativo = true, CreatedAt = DateTime.UtcNow };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        return tenant.Id;
    }

    // Executa no banco como um tenant específico (padrão: o tenant dos clientes de teste).
    public async Task ExecutarNoBancoAsync(Guid tenantId, Func<AppDbContext, Task> acao)
    {
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ITenantContext>().Definir(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await acao(db);
    }

    // Usuario do portal do cliente (perfil Cliente) vinculado a um cadastro de cliente existente.
    public HttpClient CriarClientePortal(Guid clienteId)
    {
        var client = CreateClient();
        var id = Guid.NewGuid();
        GarantirUsuario("Cliente", id, clienteId, TenantId);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GerarToken("Cliente", id, TenantId));
        return client;
    }

    // A API revalida o usuario no banco a cada requisicao; o token de teste precisa de um usuario real.
    private void GarantirUsuario(string perfil, Guid id, Guid? clienteId = null, Guid? tenantId = null)
    {
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ITenantContext>().UsarSistema();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Usuarios.Any(u => u.Id == id)) return;

        db.Usuarios.Add(new RSIV.Domain.Comum.Usuario
        {
            Id = id,
            TenantId = tenantId ?? TenantId,
            Nome = $"Teste {perfil}",
            Email = $"{id}@teste.local",
            SenhaHash = "x",
            Perfil = perfil,
            ClienteId = clienteId,
            Ativo = true,
            CreatedAt = DateTime.UtcNow
        });
        db.SaveChanges();
    }

    public Task ExecutarNoBancoAsync(Func<AppDbContext, Task> acao) => ExecutarNoBancoAsync(TenantId, acao);

    private string GerarToken(string perfil, Guid usuarioId, Guid? tenantId)
    {
        var config = Services.GetRequiredService<IConfiguration>();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
            new(ClaimTypes.Role, perfil)
        };
        if (tenantId is { } tenant)
            claims.Add(new Claim("tenant_id", tenant.ToString()));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
