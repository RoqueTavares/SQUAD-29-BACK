using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using RSIV.Api.Errors;
using RSIV.Application.Seguranca;
using RSIV.Domain;
using RSIV.Domain.Enums;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;

namespace RSIV.Api.Seguranca;

public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AppDbContext db,
    ITenantContext tenant)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Esquema = "ApiKey";
    public const string Cabecalho = "X-Api-Key";
    public const string PerfilAplicacao = Perfis.Aplicacao;

    private const int TamanhoMaximoChave = 256;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Cabecalho, out var valores) || StringValues.IsNullOrEmpty(valores))
            return AuthenticateResult.NoResult();

        var chave = valores.ToString();
        if (chave.Length == 0 || chave.Length > TamanhoMaximoChave)
            return AuthenticateResult.Fail("Chave de API inválida.");

        var hash = ChaveApiHasher.Hash(chave);
        // A chave é que identifica o tenant, então a busca atravessa tenants (o hash é único globalmente).
        var registro = await db.ChavesApi
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Hash == hash && c.Ativo, Context.RequestAborted);

        if (registro is null || !await db.Tenants.AnyAsync(t => t.Id == registro.TenantId && t.Ativo, Context.RequestAborted))
            return AuthenticateResult.Fail("Chave de API inválida.");

        tenant.Definir(registro.TenantId);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, registro.Id.ToString()),
            new Claim(ClaimTypes.Name, registro.Nome),
            new Claim(ClaimTypes.Role, PerfilAplicacao),
            new Claim(Permissoes.TenantIdClaim, registro.TenantId.ToString())
        };

        var identidade = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identidade), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.ContentType = "application/json";
        await Response.WriteAsJsonAsync(
            ErroResponse.Unico("NAO_AUTENTICADO", "Chave de API ausente ou inválida."));
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/json";
        await Response.WriteAsJsonAsync(
            ErroResponse.Unico("ACESSO_NEGADO", "Você não tem permissão para acessar este recurso."));
    }
}
