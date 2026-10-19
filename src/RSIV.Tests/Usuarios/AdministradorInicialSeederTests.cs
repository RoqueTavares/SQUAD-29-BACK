using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RSIV.Domain.Entities;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Seed;

namespace RSIV.Tests.Usuarios;

public class AdministradorInicialSeederTests
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"seed-{Guid.NewGuid()}")
        .Options);

    private static IConfiguration Config(string? email, string? senha) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seed:AdminEmail"] = email,
            ["Seed:AdminSenha"] = senha
        })
        .Build();

    private Task ExecutarAsync(IConfiguration config) =>
        AdministradorInicialSeeder.ExecutarAsync(_db, config, NullLogger.Instance);

    [Fact]
    public async Task Cria_administrador_quando_nao_ha_usuarios_e_a_configuracao_existe()
    {
        await ExecutarAsync(Config("Admin@RSIV.com", "senha-inicial-123"));

        var admin = await _db.Usuarios.SingleAsync();
        Assert.Equal("admin@rsiv.com", admin.email);
        Assert.Equal(PerfilUsuario.Administrador, admin.perfil);
        Assert.True(BCrypt.Net.BCrypt.Verify("senha-inicial-123", admin.senha_hash));
    }

    [Fact]
    public async Task Nao_cria_quando_ja_existe_algum_usuario()
    {
        _db.Usuarios.Add(new Usuario { id = Guid.NewGuid(), nome = "Gestor", email = "gestor@rsiv.com", senha_hash = "x" });
        await _db.SaveChangesAsync();

        await ExecutarAsync(Config("admin@rsiv.com", "senha-inicial-123"));

        Assert.Equal(1, await _db.Usuarios.CountAsync());
    }

    [Fact]
    public async Task Nao_cria_sem_email_ou_senha_configurados()
    {
        await ExecutarAsync(Config(email: null, senha: null));

        Assert.False(await _db.Usuarios.AnyAsync());
    }

    [Fact]
    public async Task Nao_cria_com_senha_menor_que_8_caracteres()
    {
        await ExecutarAsync(Config("admin@rsiv.com", "1234567"));

        Assert.False(await _db.Usuarios.AnyAsync());
    }
}
