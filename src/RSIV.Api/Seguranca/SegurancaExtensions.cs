using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using RSIV.Api.Errors;
using RSIV.Domain;
using RSIV.Domain.Enums;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;

namespace RSIV.Api.Seguranca;

public static class SegurancaExtensions
{
    public const string PoliticaFrontend = "frontend";
    public const string PoliticaAutenticacao = "autenticacao";
    public const string PoliticaAplicacaoVendas = "aplicacao-vendas";
    public const string PoliticaRenovacao = "renovacao";
    public const string PoliticaGeral = "geral";
    public const string PoliticaCompra = "compra";

    private const int TamanhoMinimoChaveJwt = 32;
    private const string EsquemaAutenticacaoPadrao = "Rsiv";

    public static IServiceCollection AddAutenticacao(this IServiceCollection services, IConfiguration config)
    {
        var chave = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(chave) || chave.Length < TamanhoMinimoChaveJwt || chave.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Jwt:Key ausente, com menos de {TamanhoMinimoChaveJwt} caracteres ou com valor padrão. Defina a variável Jwt__Key.");

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = EsquemaAutenticacaoPadrao;
                options.DefaultAuthenticateScheme = EsquemaAutenticacaoPadrao;
                options.DefaultChallengeScheme = EsquemaAutenticacaoPadrao;
                options.DefaultForbidScheme = EsquemaAutenticacaoPadrao;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = config["Jwt:Issuer"],
                    ValidAudience = config["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)),
                    // Só o algoritmo emitido (HS256) é aceito: defesa contra troca de algoritmo no cabeçalho.
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    // Padrão é 5 min, que estendia o access token de 15 min para ~20 min.
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RequireExpirationTime = true
                };

                options.Events = TratamentoDeErrosExtensions.EventosJwtPadronizados();

                // Le o access token do cookie HttpOnly quando a requisicao nao traz o header Authorization.
                options.Events.OnMessageReceived = context =>
                {
                    if (!context.Request.Headers.ContainsKey("Authorization") &&
                        context.Request.Cookies.TryGetValue(CookiesAutenticacao.AccessToken, out var token))
                        context.Token = token;

                    return Task.CompletedTask;
                };

                // Usuario desativado perde o acesso mesmo com token ainda nao expirado, e papel/permissoes
                // sempre refletem o banco (alteracoes de perfil valem na proxima requisicao).
                options.Events.OnTokenValidated = async context =>
                {
                    var sub = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

                    if (!Guid.TryParse(sub, out var usuarioId))
                    {
                        context.Fail("Token sem identificacao do usuario.");
                        return;
                    }

                    // O tenant sai da claim assinada do token; todas as consultas seguintes ficam restritas a ele.
                    if (!Guid.TryParse(context.Principal?.FindFirstValue(Permissoes.TenantIdClaim), out var tenantId))
                    {
                        context.Fail("Token sem identificacao do tenant.");
                        return;
                    }

                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    if (!await db.Tenants.AnyAsync(t => t.Id == tenantId && t.Ativo))
                    {
                        context.Fail("Tenant inativo ou inexistente.");
                        return;
                    }

                    context.HttpContext.RequestServices.GetRequiredService<ITenantContext>().Definir(tenantId);

                    var usuario = await db.Usuarios
                        .AsNoTracking()
                        .Include(u => u.PerfilAcesso)
                        .FirstOrDefaultAsync(u => u.Id == usuarioId);

                    if (usuario is null)
                    {
                        context.Fail("Usuario nao encontrado.");
                        return;
                    }

                    if (!usuario.Ativo)
                    {
                        context.Fail("Usuario desativado.");
                        return;
                    }

                    if (context.Principal?.Identity is ClaimsIdentity identidade)
                    {
                        foreach (var antiga in identidade.FindAll(c => c.Type == ClaimTypes.Role || c.Type == Permissoes.TipoClaim || c.Type == Permissoes.ClienteIdClaim).ToList())
                            identidade.RemoveClaim(antiga);

                        identidade.AddClaim(new Claim(ClaimTypes.Role, usuario.Perfil));
                        if (usuario.ClienteId is { } clienteId)
                            identidade.AddClaim(new Claim(Permissoes.ClienteIdClaim, clienteId.ToString()));
                        foreach (var permissao in usuario.PermissoesEfetivas())
                            identidade.AddClaim(new Claim(Permissoes.TipoClaim, permissao));
                    }
                };
            })
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
                ApiKeyAuthenticationHandler.Esquema, null)
            .AddPolicyScheme(EsquemaAutenticacaoPadrao, null, options =>
            {
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.ContainsKey(ApiKeyAuthenticationHandler.Cabecalho)
                        ? ApiKeyAuthenticationHandler.Esquema
                        : JwtBearerDefaults.AuthenticationScheme;
            });

        return services;
    }

    public static IServiceCollection AddAutorizacaoRsiv(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
            options.AddPolicy(PoliticaAplicacaoVendas, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole(Perfis.Aplicacao)));

        services.AddSingleton<IAuthorizationPolicyProvider, PermissaoPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissaoHandler>();
        services.AddScoped<RSIV.Application.PerfisAcesso.IPerfilAcessoService, RSIV.Infrastructure.Services.PerfilAcessoService>();

        return services;
    }

    public static IServiceCollection AddCorsFrontend(this IServiceCollection services, IConfiguration config)
    {
        var origens = config.GetSection("Cors:Origens").Get<string[]>() ?? [];

        services.AddCors(options => options.AddPolicy(PoliticaFrontend, politica =>
            politica.WithOrigins(origens)
                .WithHeaders("Content-Type", "Accept")
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .AllowCredentials()));

        return services;
    }

    // Atrás de um proxy com TLS, RemoteIpAddress é sempre o IP do proxy: sem isto, todos os clientes dividem o mesmo
    // balde do rate limiting. Só os proxies listados em Proxy:Confiaveis podem informar o IP/esquema reais.
    // Sem lista configurada, os cabeçalhos encaminhados são ignorados (padrão seguro).
    public static IServiceCollection AddProxiesConfiaveis(this IServiceCollection services, IConfiguration config)
    {
        var proxies = (config.GetSection("Proxy:Confiaveis").Get<string[]>() ?? [])
            .Select(IPAddress.Parse)
            .ToArray();

        if (proxies.Length == 0)
            return services;

        services.Configure<ForwardedHeadersOptions>(opcoes =>
        {
            opcoes.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            opcoes.ForwardLimit = 1;
            opcoes.KnownNetworks.Clear();
            opcoes.KnownProxies.Clear();
            foreach (var ip in proxies)
                opcoes.KnownProxies.Add(ip);
        });

        return services;
    }

    public static IServiceCollection AddLimitacaoDeTentativas(this IServiceCollection services, IConfiguration config)
    {
        var limiteTentativas = int.Parse(config["RateLimit:TentativasPorMinuto"] ?? "5");
        var limiteRenovacao = int.Parse(config["RateLimit:RenovacoesPorMinuto"] ?? "30");
        var limiteGeral = int.Parse(config["RateLimit:RequisicoesPorMinuto"] ?? "60");
        var limiteCompra = int.Parse(config["RateLimit:ComprasPorMinuto"] ?? "200");
        var limiteGlobal = int.Parse(config["RateLimit:RequisicoesGlobaisPorMinuto"] ?? "600");

        services.AddRateLimiter(opcoes =>
        {
            opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Limite global, aplicado a toda rota (inclusive as que não têm política própria).
            // Particiona pelo usuário autenticado e, sem autenticação, pelo IP. Por isso o UseRateLimiter
            // deve vir depois do UseAuthentication no pipeline.
            opcoes.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
            {
                var chave = contexto.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? contexto.User.FindFirstValue("sub")
                    ?? ChaveParticao(contexto);

                return RateLimitPartition.GetFixedWindowLimiter($"global:{chave}", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limiteGlobal,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });

            // Politica de autenticacao: por IP, janela apertada para evitar forca bruta.
            opcoes.AddPolicy(PoliticaAutenticacao, contexto =>
                RateLimitPartition.GetFixedWindowLimiter(
                    contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limiteTentativas,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            // Renovacao de sessao (refresh): contador proprio, para nao consumir a cota de tentativas de login.
            opcoes.AddPolicy(PoliticaRenovacao, contexto =>
                RateLimitPartition.GetFixedWindowLimiter(
                    $"renovacao:{ChaveParticao(contexto)}",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limiteRenovacao,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            // Politica geral: por IP, 60 req/min.
            opcoes.AddPolicy(PoliticaGeral, contexto =>
                RateLimitPartition.GetFixedWindowLimiter(
                    $"geral:{ChaveParticao(contexto)}",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limiteGeral,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            // Politica de compra: limite mais folgado para suportar picos na rota de transacoes.
            opcoes.AddPolicy(PoliticaCompra, contexto =>
                RateLimitPartition.GetFixedWindowLimiter(
                    $"compra:{ChaveParticao(contexto)}",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limiteCompra,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            opcoes.OnRejected = async (contexto, cancelamento) =>
            {
                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    contexto.HttpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds + 1).ToString();

                contexto.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                contexto.HttpContext.Response.ContentType = "application/json";
                await contexto.HttpContext.Response.WriteAsJsonAsync(
                    ErroResponse.Unico("MUITAS_REQUISICOES", "Limite de requisicoes atingido. Consulte o cabecalho Retry-After."),
                    cancelamento);
            };
        });

        return services;
    }

    // O limiter roda antes da autenticacao; particionar pelo valor de X-Api-Key permitiria burlar o limite
    // (e testar chaves sem freio) bastando trocar o valor a cada requisicao. Por isso a particao e sempre o IP.
    private static string ChaveParticao(HttpContext contexto) =>
        contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";
}
