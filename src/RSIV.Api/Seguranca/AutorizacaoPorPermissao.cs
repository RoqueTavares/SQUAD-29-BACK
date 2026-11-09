using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using RSIV.Domain.Seguranca;

namespace RSIV.Api.Seguranca;

// Uso: [RequerPermissao(Permissoes.CampanhasVer)] em controllers/actions.
public sealed class RequerPermissaoAttribute : AuthorizeAttribute
{
    public const string Prefixo = "perm:";

    // Com várias permissões, basta uma delas (OU).
    public RequerPermissaoAttribute(params string[] permissoes) => Policy = Prefixo + string.Join('|', permissoes);
}

public sealed class PermissaoRequirement(IReadOnlyList<string> permissoes) : IAuthorizationRequirement
{
    public IReadOnlyList<string> Permissoes { get; } = permissoes;
}

public sealed class PermissaoHandler : AuthorizationHandler<PermissaoRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissaoRequirement requirement)
    {
        var usuario = context.User;

        // Papéis de sistema valem mesmo em tokens sem claims de permissão; perfis personalizados dependem das claims.
        var atende = requirement.Permissoes.Any(permissao =>
            usuario.FindAll(ClaimTypes.Role).Any(r => Permissoes.PorPapel(r.Value).Contains(permissao))
            || usuario.HasClaim(Permissoes.TipoClaim, permissao));
        if (atende)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public sealed class PermissaoPolicyProvider(IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _padrao = new(options);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _padrao.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _padrao.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(RequerPermissaoAttribute.Prefixo, StringComparison.Ordinal))
            return _padrao.GetPolicyAsync(policyName);

        var permissoes = policyName[RequerPermissaoAttribute.Prefixo.Length..]
            .Split('|', StringSplitOptions.RemoveEmptyEntries);
        if (permissoes.Length == 0 || permissoes.Any(p => !Permissoes.Conhecidas.Contains(p)))
            return Task.FromResult<AuthorizationPolicy?>(null);

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissaoRequirement(permissoes))
            .Build();
        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
