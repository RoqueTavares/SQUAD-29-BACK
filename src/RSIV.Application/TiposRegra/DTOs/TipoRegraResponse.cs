namespace RSIV.Application.TiposRegra.DTOs;

public record TipoRegraResponse(
    Guid Id,
    string Codigo,
    string Nome,
    string? Descricao,
    bool Ativo,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
