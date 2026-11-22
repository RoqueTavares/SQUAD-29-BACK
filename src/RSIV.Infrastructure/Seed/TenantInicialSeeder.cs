using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Seed;

// Garante o tenant inicial (Seed:TenantSlug, padrão "padrao"). Nos bancos migrados ele já existe, criado pela
// migration de multi-tenancy com os dados anteriores; em banco novo é criado aqui. Devolve o id do tenant ou
// null quando ainda há migrations pendentes. Os demais seeders rodam dentro desse tenant.
public static class TenantInicialSeeder
{
    private const int TamanhoMaximoNome = 200;
    private const int TamanhoMaximoSlug = 100;

    public static async Task<Guid?> ExecutarAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        if (db.Database.IsRelational() && (await db.Database.GetPendingMigrationsAsync()).Any())
        {
            logger.LogWarning("Tenant inicial não verificado: existem migrations pendentes. Rode 'dotnet ef database update' e reinicie a API.");
            return null;
        }

        var slug = (config["Seed:TenantSlug"] ?? "padrao").Trim().ToLowerInvariant();
        if (slug.Length == 0 || slug.Length > TamanhoMaximoSlug)
            slug = "padrao";

        var existente = await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Slug == slug);
        if (existente is not null)
            return existente.Id;

        var nome = (config["Seed:TenantNome"] ?? "Padrão").Trim();
        if (nome.Length == 0 || nome.Length > TamanhoMaximoNome)
            nome = "Padrão";

        var agora = DateTime.UtcNow;
        var tenant = new Tenant
        {
            // O slug padrão usa o id fixo da migration, para banco novo e banco migrado serem idênticos.
            Id = slug == "padrao" ? Tenant.PadraoId : Guid.NewGuid(),
            Nome = nome,
            Slug = slug,
            Ativo = true,
            CreatedAt = agora,
            UpdatedAt = agora
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        logger.LogInformation("Tenant inicial {Slug} criado.", slug);
        return tenant.Id;
    }
}
