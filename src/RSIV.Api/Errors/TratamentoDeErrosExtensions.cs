using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Errors;

public static class TratamentoDeErrosExtensions
{
    private const string CodigoCampoInvalido = "CAMPO_INVALIDO";

    public static IServiceCollection AddTratamentoDeErros(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = context =>
                new BadRequestObjectResult(new ErroResponse(ErrosDeValidacao(context))));
        return services;
    }

    public static JwtBearerEvents EventosJwtPadronizados() => new()
    {
        OnChallenge = async context =>
        {
            context.HandleResponse();
            await EscreverAsync(context.Response, StatusCodes.Status401Unauthorized,
                ErroResponse.Unico("NAO_AUTENTICADO", "Token de acesso ausente, inválido ou expirado."));
        },
        OnForbidden = context =>
            EscreverAsync(context.Response, StatusCodes.Status403Forbidden,
                ErroResponse.Unico("ACESSO_NEGADO", "Você não tem permissão para acessar este recurso."))
    };

    private static Task EscreverAsync(HttpResponse response, int status, ErroResponse corpo)
    {
        response.StatusCode = status;
        return response.WriteAsJsonAsync(corpo);
    }

    private static List<ErroDetalhe> ErrosDeValidacao(ActionContext context)
    {
        var parametrosDeCorpo = context.ActionDescriptor.Parameters
            .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var erros = context.ModelState
            .Where(entrada => entrada.Value?.Errors.Count > 0 && !parametrosDeCorpo.Contains(entrada.Key))
            .SelectMany(entrada => entrada.Value!.Errors.Select(erro =>
                new ErroDetalhe(NomeDoCampo(entrada.Key), CodigoCampoInvalido, Mensagem(entrada.Key, erro))))
            .ToList();

        if (erros.Count == 0)
            erros.Add(new ErroDetalhe(null, "CORPO_INVALIDO", "O corpo da requisição está ausente ou malformado."));

        return erros;
    }

    private static string? NomeDoCampo(string chave)
    {
        var caminho = chave.StartsWith('$') ? chave.TrimStart('$').TrimStart('.') : chave;
        if (caminho.Length == 0) return null;

        return string.Join('.', caminho.Split('.').Select(parte =>
            parte.Length == 0 ? parte : char.ToLowerInvariant(parte[0]) + parte[1..]));
    }

    private static string Mensagem(string chave, ModelError erro)
    {
        if (chave.StartsWith('$')) return "Valor em formato inválido.";
        return string.IsNullOrWhiteSpace(erro.ErrorMessage) ? "Valor inválido." : erro.ErrorMessage;
    }
}
