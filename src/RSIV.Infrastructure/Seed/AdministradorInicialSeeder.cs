using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Seed;

public static class AdministradorInicialSeeder
{
    private const int TamanhoMinimoSenha = 8;
    private const string MarcadorSenhaDeExemplo = "change_me";

    public static async Task ExecutarAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        var email = config["Seed:AdminEmail"];
        var senha = config["Seed:AdminSenha"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            return;

        if (senha.Contains(MarcadorSenhaDeExemplo, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Administrador inicial não criado: Seed:AdminSenha usa o valor de exemplo. Defina uma senha própria.");
            return;
        }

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
        var emailNormalizado = EmailNormalizador.Normalizar(email);
        db.Usuarios.Add(new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = config["Seed:AdminNome"] ?? "Administrador",
            Email = emailNormalizado,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(senha),
            Perfil = PerfilUsuario.Administrador.ToString(),
            CreatedAt = agora,
            UpdatedAt = agora
        });
        await db.SaveChangesAsync();

        logger.LogInformation("Administrador inicial {Email} criado.", emailNormalizado);
    }
}
