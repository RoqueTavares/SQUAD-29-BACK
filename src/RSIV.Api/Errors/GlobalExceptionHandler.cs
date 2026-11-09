using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Errors;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, resposta) = Mapear(exception);

        if (status >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro não tratado em {Metodo} {Caminho}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(resposta, cancellationToken);
        return true;
    }

    private static (int Status, ErroResponse Resposta) Mapear(Exception exception) => exception switch
    {
        ValidacaoException e => (StatusCodes.Status400BadRequest, new ErroResponse(e.Erros)),
        NaoAutenticadoException e => (StatusCodes.Status401Unauthorized, new ErroResponse(e.Erros)),
        AcessoNegadoException e => (StatusCodes.Status403Forbidden, new ErroResponse(e.Erros)),
        NaoEncontradoException e => (StatusCodes.Status404NotFound, new ErroResponse(e.Erros)),
        ConflitoException e => (StatusCodes.Status409Conflict, new ErroResponse(e.Erros)),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
            (StatusCodes.Status409Conflict,
             ErroResponse.Unico("REGISTRO_DUPLICADO", "Já existe um registro com esses dados.")),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
            (StatusCodes.Status409Conflict,
             ErroResponse.Unico("REGISTRO_EM_USO", "O registro está vinculado a outros dados e não pode ser alterado.")),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.CheckViolation } } =>
            (StatusCodes.Status400BadRequest,
             ErroResponse.Unico("DADOS_INVALIDOS", "Os dados informados violam uma regra de integridade.")),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.StringDataRightTruncation } } =>
            (StatusCodes.Status400BadRequest,
             ErroResponse.Unico("DADOS_INVALIDOS", "Um dos campos excede o tamanho permitido.")),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.NumericValueOutOfRange } } =>
            (StatusCodes.Status400BadRequest,
             ErroResponse.Unico("DADOS_INVALIDOS", "Um dos valores numéricos está fora do intervalo permitido.")),

        DbUpdateConcurrencyException =>
            (StatusCodes.Status409Conflict,
             ErroResponse.Unico("CONFLITO_CONCORRENCIA", "O registro foi alterado por outra operação. Tente novamente.")),

        BadHttpRequestException e when e.StatusCode is >= 400 and < 500 =>
            (e.StatusCode,
             ErroResponse.Unico("REQUISICAO_INVALIDA", "A requisição não pôde ser processada.")),

        _ => (StatusCodes.Status500InternalServerError,
              ErroResponse.Unico("ERRO_INTERNO", "Ocorreu um erro inesperado. Tente novamente mais tarde."))
    };
}
