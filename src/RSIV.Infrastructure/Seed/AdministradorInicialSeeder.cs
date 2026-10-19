using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RSIV.Domain.Entities;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Seed;

public static class AdministradorInicialSeeder
{
    private const int TamanhoMinimoSenha = 8;

    public static async Task ExecutarAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        var email = config["Seed:AdminEmail"];
        var senha = config["Seed:AdminSenha"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            return;

        if (senha.Length < TamanhoMinimoSenha)
        {
            logger.LogWarning("Administrador inicial não criado: Seed:AdminSenha precisa ter no mínimo {Tamanho} caracteres.",
                TamanhoMinimoSenha);
            return;
        }

        if (db.Database.IsRelational() && (await db.Database.GetPendingMigrationsAsync()).Any())
        {
            logger.LogWarning("Administrador inicial não criado: existem migrations pendentes. Rode 'dotnet ef database update' e reinicie a API.");
            return;
        }

        if (await db.Usuarios.AnyAsync())
            return;

        var agora = DateTime.UtcNow;
        db.Usuarios.Add(new Usuario
        {
            id = Guid.NewGuid(),
            nome = config["Seed:AdminNome"] ?? "Administrador",
            email = Usuario.NormalizarEmail(email),
            senha_hash = BCrypt.Net.BCrypt.HashPassword(senha),
            perfil = PerfilUsuario.Administrador,
            created_at = agora,
            updated_at = agora
        });
        await db.SaveChangesAsync();

        logger.LogInformation("Administrador inicial {Email} criado.", Usuario.NormalizarEmail(email));
    }
}
