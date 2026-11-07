using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using RSIV.Api.Errors;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;

namespace RSIV.Api.Seguranca;

public static class SegurancaExtensions
{
    public const string PoliticaFrontend = "frontend";
    public const string PoliticaAutenticacao = "autenticacao";
    public const string PoliticaAplicacaoVendas = "aplicacao-vendas";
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
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave))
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

                // Usuario desativado perde o acesso mesmo com token ainda nao expirado.
                options.Events.OnTokenValidated = async context =>
                {
                    var sub = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

                    if (!Guid.TryParse(sub, out var usuarioId))
                    {
                        context.Fail("Token sem identificacao do usuario.");
                        return;
                    }

                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    var ativo = await db.Usuarios
                        .AsNoTracking()
                        .Where(u => u.Id == usuarioId)
                        .Select(u => (bool?)u.Ativo)
                        .FirstOrDefaultAsync();

                    if (ativo is false)
                        context.Fail("Usuario desativado.");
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

    public static IServiceCollection AddLimitacaoDeTentativas(this IServiceCollection services, IConfiguration config)
    {
        var limiteTentativas = int.Parse(config["RateLimit:TentativasPorMinuto"] ?? "5");
        var limiteGeral = int.Parse(config["RateLimit:RequisicoesPorMinuto"] ?? "60");
        var limiteCompra = int.Parse(config["RateLimit:ComprasPorMinuto"] ?? "200");

        services.AddRateLimiter(opcoes =>
        {
            opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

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

            // Politica geral: por IP ou chave de API, 60 req/min.
            opcoes.AddPolicy(PoliticaGeral, contexto =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ChaveParticao(contexto),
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

    private static string ChaveParticao(HttpContext contexto) =>
        contexto.Request.Headers.TryGetValue(ApiKeyAuthenticationHandler.Cabecalho, out var chave) && !string.IsNullOrEmpty(chave)
            ? $"apikey:{chave}"
            : contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido";
}
