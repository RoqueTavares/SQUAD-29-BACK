using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RSIV.Api.Errors;
using RSIV.Domain.Exceptions;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Errors;

public class GlobalExceptionHandlerTests
{
    public static TheoryData<Exception, int> ExcecoesDeDominio => new()
    {
        { new ValidacaoException("CAMPO_INVALIDO", "Campo inválido.", "email"), StatusCodes.Status400BadRequest },
        { new NaoAutenticadoException("CREDENCIAIS_INVALIDAS", "Email ou senha inválidos."), StatusCodes.Status401Unauthorized },
        { new AcessoNegadoException("ACESSO_NEGADO", "Sem permissão."), StatusCodes.Status403Forbidden },
        { new NaoEncontradoException("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada."), StatusCodes.Status404NotFound },
        { new ConflitoException("EMAIL_JA_CADASTRADO", "Email já cadastrado.", "email"), StatusCodes.Status409Conflict },
    };

    [Theory]
    [MemberData(nameof(ExcecoesDeDominio))]
    public async Task Excecao_de_dominio_vira_o_status_http_correspondente(Exception excecao, int statusEsperado)
    {
        var (status, _) = await TratarAsync(excecao);

        Assert.Equal(statusEsperado, status);
    }

    [Fact]
    public async Task Corpo_segue_o_formato_campo_codigo_mensagem()
    {
        var (_, erros) = await TratarAsync(
            new ConflitoException("EMAIL_JA_CADASTRADO", "Email já cadastrado.", "email"));

        var erro = Assert.Single(erros);
        Assert.Equal("email", erro.Campo());
        Assert.Equal("EMAIL_JA_CADASTRADO", erro.Codigo());
        Assert.Equal("Email já cadastrado.", erro.Mensagem());
    }

    [Fact]
    public async Task Erro_sem_campo_especifico_devolve_campo_nulo()
    {
        var (_, erros) = await TratarAsync(
            new NaoEncontradoException("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada."));

        Assert.Equal(JsonValueKind.Null, Assert.Single(erros).GetProperty("campo").ValueKind);
    }

    [Fact]
    public async Task Validacao_com_varios_campos_devolve_todos_os_erros()
    {
        var excecao = new ValidacaoException(
        [
            new ErroDetalhe("email", "CAMPO_INVALIDO", "Email inválido."),
            new ErroDetalhe("senha", "CAMPO_INVALIDO", "Senha curta.")
        ]);

        var (status, erros) = await TratarAsync(excecao);

        Assert.Equal(StatusCodes.Status400BadRequest, status);
        Assert.Equal(["email", "senha"], erros.Select(e => e.Campo()));
    }

    [Fact]
    public async Task Excecao_inesperada_vira_500_sem_expor_detalhes_internos()
    {
        var (status, erros) = await TratarAsync(
            new InvalidOperationException("SELECT * FROM \"Usuario\" falhou: senha do banco xyz"));

        Assert.Equal(StatusCodes.Status500InternalServerError, status);
        var erro = Assert.Single(erros);
        Assert.Equal("ERRO_INTERNO", erro.Codigo());
        Assert.DoesNotContain("Usuario", erro.Mensagem());
    }

    [Fact]
    public async Task Violacao_de_unicidade_no_postgres_vira_409()
    {
        var excecao = new DbUpdateException("erro ao salvar",
            new PostgresException("duplicate key", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation));

        var (status, erros) = await TratarAsync(excecao);

        Assert.Equal(StatusCodes.Status409Conflict, status);
        Assert.Equal("REGISTRO_DUPLICADO", Assert.Single(erros).Codigo());
    }

    [Fact]
    public async Task Violacao_de_chave_estrangeira_no_postgres_vira_409()
    {
        var excecao = new DbUpdateException("erro ao salvar",
            new PostgresException("fk violation", "ERROR", "ERROR", PostgresErrorCodes.ForeignKeyViolation));

        var (status, erros) = await TratarAsync(excecao);

        Assert.Equal(StatusCodes.Status409Conflict, status);
        Assert.Equal("REGISTRO_EM_USO", Assert.Single(erros).Codigo());
    }

    private static async Task<(int Status, JsonElement[] Erros)> TratarAsync(Exception excecao)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        var tratado = await handler.TryHandleAsync(context, excecao, CancellationToken.None);

        Assert.True(tratado);
        Assert.StartsWith("application/json", context.Response.ContentType);
        context.Response.Body.Position = 0;
        var corpo = await JsonSerializer.DeserializeAsync<JsonElement>(context.Response.Body);
        return (context.Response.StatusCode, corpo.GetProperty("erros").EnumerateArray().ToArray());
    }
}
