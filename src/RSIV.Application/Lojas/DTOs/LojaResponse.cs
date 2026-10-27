namespace RSIV.Application.Lojas.DTOs;

public record LojaResponse(
    Guid Id,
    Guid GrupoId,
    string Nome,
    string? Cnpj,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
