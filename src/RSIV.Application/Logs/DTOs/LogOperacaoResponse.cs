namespace RSIV.Application.Logs.DTOs;

public record LogOperacaoResponse(
    Guid Id,
    string Operacao,
    string Entidade,
    Guid? EntidadeId,
    Guid? UsuarioId,
    DateTime DataOperacao,
    string? Detalhes);

public record ListarLogsRequest(
    string? Entidade,
    string? Operacao,
    DateTime? De,
    DateTime? Ate,
    int Page,
    int PageSize);
