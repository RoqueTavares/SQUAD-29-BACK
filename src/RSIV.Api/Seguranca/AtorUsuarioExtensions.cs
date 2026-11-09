using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using RSIV.Application.Usuarios;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;

namespace RSIV.Api.Seguranca;

public static class AtorUsuarioExtensions
{
    public static AtorUsuario ParaAtor(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(sub, out var id))
            throw new NaoAutenticadoException("TOKEN_INVALIDO", "Token sem identificação do usuário.");

        var admin = user.IsInRole(nameof(PerfilUsuario.Administrador));
        var permissoes = new HashSet<string>(
            user.FindAll(Permissoes.TipoClaim).Select(c => c.Value).Where(Permissoes.Conhecidas.Contains),
            StringComparer.Ordinal);

        foreach (var papel in user.FindAll(ClaimTypes.Role))
            permissoes.UnionWith(Permissoes.PorPapel(papel.Value));

        return new AtorUsuario(id, admin, permissoes);
    }
}
