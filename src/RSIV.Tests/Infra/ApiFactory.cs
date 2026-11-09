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
using RSIV.Infrastructure.Data;

namespace RSIV.Tests.Infra;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _nomeBanco = $"rsiv-testes-{Guid.NewGuid()}";

    public ConcurrentQueue<string> Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("RateLimit:TentativasPorMinuto", "1000");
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

    public HttpClient CriarClienteAutenticado(string perfil, Guid? usuarioId = null)
    {
        var client = CreateClient();
        var id = usuarioId ?? Guid.NewGuid();
        GarantirUsuario(perfil, id);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GerarToken(perfil, id));
        return client;
    }

    // Usuario do portal do cliente (perfil Cliente) vinculado a um cadastro de cliente existente.
    public HttpClient CriarClientePortal(Guid clienteId)
    {
        var client = CreateClient();
        var id = Guid.NewGuid();
        GarantirUsuario("Cliente", id, clienteId);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", GerarToken("Cliente", id));
        return client;
    }

    // A API revalida o usuario no banco a cada requisicao; o token de teste precisa de um usuario real.
    private void GarantirUsuario(string perfil, Guid id, Guid? clienteId = null)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Usuarios.Any(u => u.Id == id)) return;

        db.Usuarios.Add(new RSIV.Domain.Comum.Usuario
        {
            Id = id,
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

    public async Task ExecutarNoBancoAsync(Func<AppDbContext, Task> acao)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await acao(db);
    }

    private string GerarToken(string perfil, Guid usuarioId)
    {
        var config = Services.GetRequiredService<IConfiguration>();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
                new Claim(ClaimTypes.Role, perfil)
            ],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
