namespace RSIV.Application.GruposLojas.DTOs;

public record GrupoLojasResponse(
    Guid Id,
    string Nome,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);