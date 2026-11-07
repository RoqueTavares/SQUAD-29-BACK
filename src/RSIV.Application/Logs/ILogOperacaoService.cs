namespace RSIV.Application.Logs;

public interface ILogOperacaoService
{
    Task RegistrarAsync(string operacao, string entidade, Guid? entidadeId, Guid? usuarioId, string? detalhes = null, CancellationToken ct = default);
}
