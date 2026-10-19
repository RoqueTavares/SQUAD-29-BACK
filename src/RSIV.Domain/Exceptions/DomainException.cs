namespace RSIV.Domain.Exceptions;

public record ErroDetalhe(string? Campo, string Codigo, string Mensagem);

public abstract class DomainException : Exception
{
    protected DomainException(IReadOnlyList<ErroDetalhe> erros)
        : base(erros.Count > 0 ? erros[0].Mensagem : null)
    {
        Erros = erros;
    }

    protected DomainException(string codigo, string mensagem, string? campo)
        : this([new ErroDetalhe(campo, codigo, mensagem)])
    {
    }

    public IReadOnlyList<ErroDetalhe> Erros { get; }
}

public class ValidacaoException : DomainException
{
    public ValidacaoException(IReadOnlyList<ErroDetalhe> erros) : base(erros) { }

    public ValidacaoException(string codigo, string mensagem, string? campo = null)
        : base(codigo, mensagem, campo) { }
}

public class NaoAutenticadoException(string codigo, string mensagem)
    : DomainException(codigo, mensagem, null);

public class AcessoNegadoException(string codigo, string mensagem)
    : DomainException(codigo, mensagem, null);

public class NaoEncontradoException(string codigo, string mensagem)
    : DomainException(codigo, mensagem, null);

public class ConflitoException(string codigo, string mensagem, string? campo = null)
    : DomainException(codigo, mensagem, campo);
