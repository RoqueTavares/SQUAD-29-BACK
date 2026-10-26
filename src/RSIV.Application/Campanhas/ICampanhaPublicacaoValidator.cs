using RSIV.Domain.Exceptions;

namespace RSIV.Application.Campanhas;

public interface ICampanhaPublicacaoValidator
{
    Task<IReadOnlyList<ErroDetalhe>> ValidarAsync(Guid campanhaId);
}
