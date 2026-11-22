using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using RSIV.Application.Auth;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class AuthService(AppDbContext db, IConfiguration config) : IAuthService
{
    private const int TamanhoRefreshTokenBytes = 64;
    private static readonly string HashFicticio = BCrypt.Net.BCrypt.HashPassword("senha-ficticia-para-tempo-constante");

    public async Task<SessaoAutenticada?> LoginAsync(LoginCommand command)
    {
        var email = EmailNormalizador.Normalizar(command.Email);
        // Login é anterior ao tenant: o e-mail é único globalmente e é ele que resolve o tenant do usuário.
        var usuario = await db.Usuarios.IgnoreQueryFilters().Include(u => u.PerfilAcesso).FirstOrDefaultAsync(u => u.Email == email);

        // Confere a senha mesmo sem usuário, para o tempo de resposta não revelar quais e-mails existem.
        var senhaConfere = BCrypt.Net.BCrypt.Verify(command.Senha, usuario?.SenhaHash ?? HashFicticio);

        if (usuario is null || !usuario.Ativo || !senhaConfere || !await TenantAtivoAsync(usuario.TenantId))
            return null;

        var sessao = EmitirSessao(usuario);
        await db.SaveChangesAsync();
        return sessao;
    }

    public async Task<SessaoAutenticada> RenovarAsync(string refreshToken)
    {
        var token = await db.RefreshTokens
            .IgnoreQueryFilters()
            .Include(t => t.Usuario).ThenInclude(u => u.PerfilAcesso)
            .FirstOrDefaultAsync(t => t.TokenHash == HashDoToken(refreshToken))
            ?? throw SessaoInvalida();

        if (token.RevogadoEm is not null)
        {
            // Token já rotacionado foi reapresentado: indício de roubo. Encerra todas as sessões do usuário.
            await RevogarTodosAsync(token.UsuarioId);
            await db.SaveChangesAsync();
            throw SessaoInvalida();
        }

        if (token.ExpiraEm <= DateTime.UtcNow || !token.Usuario.Ativo || !await TenantAtivoAsync(token.Usuario.TenantId))
            throw SessaoInvalida();

        token.RevogadoEm = DateTime.UtcNow;
        var sessao = EmitirSessao(token.Usuario);
        await db.SaveChangesAsync();
        return sessao;
    }

    public async Task RevogarAsync(string? refreshToken)
    {
        if (string.IsNullOrEmpty(refreshToken)) return;

        var token = await db.RefreshTokens.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.TokenHash == HashDoToken(refreshToken));
        if (token is null || token.RevogadoEm is not null) return;

        token.RevogadoEm = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task<UsuarioAutenticado?> ObterUsuarioAsync(Guid usuarioId)
    {
        var usuario = await db.Usuarios.AsNoTracking().Include(u => u.PerfilAcesso).FirstOrDefaultAsync(u => u.Id == usuarioId);
        return usuario is null || !usuario.Ativo ? null : ParaUsuario(usuario);
    }

    private SessaoAutenticada EmitirSessao(Usuario usuario)
    {
        var agora = DateTime.UtcNow;
        var accessTokenExpiraEm = agora.AddMinutes(int.Parse(config["Jwt:ExpiresInMinutes"] ?? "15"));
        var refreshTokenExpiraEm = agora.AddDays(int.Parse(config["Jwt:RefreshTokenDias"] ?? "7"));

        var refreshToken = GerarRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            TenantId = usuario.TenantId,
            UsuarioId = usuario.Id,
            TokenHash = HashDoToken(refreshToken),
            CreatedAt = agora,
            ExpiraEm = refreshTokenExpiraEm
        });

        return new SessaoAutenticada(
            new LoginResult(ParaUsuario(usuario), accessTokenExpiraEm),
            GerarAccessToken(usuario, accessTokenExpiraEm),
            refreshToken,
            refreshTokenExpiraEm);
    }

    private string GerarAccessToken(Usuario usuario, DateTime expiraEm)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(ClaimTypes.Role, usuario.Perfil),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(Permissoes.TenantIdClaim, usuario.TenantId.ToString())
        };
        if (usuario.ClienteId is { } clienteId)
            claims.Add(new Claim(Permissoes.ClienteIdClaim, clienteId.ToString()));
        claims.AddRange(usuario.PermissoesEfetivas().Select(p => new Claim(Permissoes.TipoClaim, p)));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: expiraEm,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task RevogarTodosAsync(Guid usuarioId)
    {
        var agora = DateTime.UtcNow;
        var ativos = await db.RefreshTokens
            .IgnoreQueryFilters()
            .Where(t => t.UsuarioId == usuarioId && t.RevogadoEm == null)
            .ToListAsync();

        foreach (var token in ativos)
            token.RevogadoEm = agora;
    }

    // Tenant suspenso não autentica nem renova sessão.
    private Task<bool> TenantAtivoAsync(Guid tenantId) =>
        db.Tenants.AnyAsync(t => t.Id == tenantId && t.Ativo);

    private static string GerarRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(TamanhoRefreshTokenBytes))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    // O refresh token nunca é guardado em claro: no banco fica apenas o hash SHA-256.
    private static string HashDoToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static UsuarioAutenticado ParaUsuario(Usuario usuario) =>
        new(usuario.Id, usuario.Nome, usuario.Email, usuario.Perfil, usuario.PermissoesEfetivas(), usuario.PerfilAcesso?.Nome, usuario.ClienteId);

    private static NaoAutenticadoException SessaoInvalida() =>
        new("SESSAO_INVALIDA", "Sessão inválida ou expirada.");
}
