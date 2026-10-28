namespace RSIV.Application.Canais.DTOs;

public record CanalResponse(
    Guid Id,
    string Nome,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);
