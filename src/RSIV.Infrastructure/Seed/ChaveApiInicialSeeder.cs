using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RSIV.Application.Seguranca;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Seed;

public static class ChaveApiInicialSeeder
{
    private const int TamanhoMinimoChave = 32;
    private const int TamanhoMaximoChave = 256;
    private const string MarcadorChaveDeExemplo = "change_me";

    public static async Task ExecutarAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        var chave = config["Seed:ApiKey"];
        if (string.IsNullOrWhiteSpace(chave))
            return;

        if (chave.Length < TamanhoMinimoChave || chave.Length > TamanhoMaximoChave)
        {
            logger.LogWarning(
                "Chave de API inicial não criada: Seed:ApiKey deve ter entre {Minimo} e {Maximo} caracteres.",
                TamanhoMinimoChave,
                TamanhoMaximoChave);
            return;
        }

        if (chave.Contains(MarcadorChaveDeExemplo, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Chave de API inicial não criada: Seed:ApiKey usa o valor de exemplo. Defina uma chave própria.");
            return;
        }

        if (db.Database.IsRelational() && (await db.Database.GetPendingMigrationsAsync()).Any())
        {
            logger.LogWarning("Chave de API inicial não criada: existem migrations pendentes. Rode 'dotnet ef database update' e reinicie a API.");
            return;
        }

        var hash = ChaveApiHasher.Hash(chave);
        // O hash é único entre todos os tenants (a chave identifica o tenant), então a checagem ignora o filtro.
        if (await db.ChavesApi.IgnoreQueryFilters().AnyAsync(c => c.Hash == hash))
            return;

        var nome = config["Seed:ApiKeyNome"]?.Trim();
        if (string.IsNullOrEmpty(nome))
            nome = "Sistema de vendas";

        db.ChavesApi.Add(new ChaveApi
        {
            Id = Guid.NewGuid(),
            Nome = nome.Length <= 100 ? nome : nome[..100],
            Hash = hash,
            Ativo = true,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        logger.LogInformation("Chave de API inicial {Nome} criada.", nome);
    }
}
