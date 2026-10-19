using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using RSIV.Application.Auth;
using RSIV.Domain.Entities;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class AuthService(AppDbContext db, IConfiguration config) : IAuthService
{
    public async Task<LoginResult?> LoginAsync(LoginCommand command)
    {
        var email = Usuario.NormalizarEmail(command.Email);
        var usuario = await db.Usuarios
            .FirstOrDefaultAsync(u => u.email == email);

        if (usuario is null || !BCrypt.Net.BCrypt.Verify(command.Senha, usuario.senha_hash))
            return null;

        var jwtKey = config["Jwt:Key"]!;
        var issuer = config["Jwt:Issuer"]!;
        var audience = config["Jwt:Audience"]!;
        var expiresInHours = int.Parse(config["Jwt:ExpiresInHours"] ?? "1");

        var expiresAt = DateTime.UtcNow.AddHours(expiresInHours);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.email),
            new Claim(ClaimTypes.Role, usuario.perfil.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        return new LoginResult(tokenString, usuario.perfil.ToString(), expiresAt);
    }
}
