namespace RSIV.Application.TiposBeneficio.DTOs;

public record TipoBeneficioResponse(
    Guid Id,
    string Codigo,
    string Nome,
    string? Descricao,
    string? UnidadeValor,
    bool Ativo,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
