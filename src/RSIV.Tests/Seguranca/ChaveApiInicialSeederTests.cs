using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RSIV.Application.Seguranca;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Seed;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Seguranca;

public class ChaveApiInicialSeederTests
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"seed-api-{Guid.NewGuid()}")
        .Options);

    private static IConfiguration Config(string? chave, string? nome = null) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seed:ApiKey"] = chave,
            ["Seed:ApiKeyNome"] = nome
        })
        .Build();

    private Task ExecutarAsync(IConfiguration config) =>
        ChaveApiInicialSeeder.ExecutarAsync(_db, config, NullLogger.Instance);

    [Fact]
    public async Task Cria_chave_armazenando_apenas_o_hash()
    {
        const string chave = "chave-inicial-segura-com-mais-de-32-caracteres";

        await ExecutarAsync(Config(chave, "Sistema de vendas"));

        var registro = await _db.ChavesApi.SingleAsync();
        Assert.Equal("Sistema de vendas", registro.Nome);
        Assert.Equal(ChaveApiHasher.Hash(chave), registro.Hash);
        Assert.NotEqual(chave, registro.Hash);
        Assert.True(registro.Ativo);
    }

    [Fact]
    public async Task Nao_cria_sem_chave_ou_com_chave_curta()
    {
        await ExecutarAsync(Config(null));
        await ExecutarAsync(Config("chave-curta"));

        Assert.False(await _db.ChavesApi.AnyAsync());
    }

    [Fact]
    public async Task Nao_cria_com_chave_de_exemplo()
    {
        await ExecutarAsync(Config("change_me-chave-de-exemplo-com-32-caracteres"));

        Assert.False(await _db.ChavesApi.AnyAsync());
    }

    [Fact]
    public async Task Nao_duplica_a_mesma_chave()
    {
        const string chave = "chave-inicial-segura-com-mais-de-32-caracteres";

        await ExecutarAsync(Config(chave));
        await ExecutarAsync(Config(chave));

        Assert.Equal(1, await _db.ChavesApi.CountAsync());
    }

    [Fact]
    public async Task Nao_registra_a_chave_em_log()
    {
        const string chave = "chave-inicial-segura-com-mais-de-32-caracteres";
        var logs = new ConcurrentQueue<string>();
        var logger = new CapturingLoggerProvider(logs).CreateLogger("seed");

        await ChaveApiInicialSeeder.ExecutarAsync(_db, Config(chave), logger);

        Assert.DoesNotContain(logs, log => log.Contains(chave, StringComparison.Ordinal));
    }
}
