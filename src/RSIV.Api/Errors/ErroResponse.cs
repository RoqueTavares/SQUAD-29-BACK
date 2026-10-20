using RSIV.Domain.Exceptions;

namespace RSIV.Api.Errors;

public record ErroResponse(IReadOnlyList<ErroDetalhe> Erros)
{
    public static ErroResponse Unico(string codigo, string mensagem, string? campo = null) =>
        new([new ErroDetalhe(campo, codigo, mensagem)]);
}
