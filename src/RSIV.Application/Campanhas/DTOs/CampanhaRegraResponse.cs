namespace RSIV.Application.Campanhas.DTOs;

public record CampanhaRegraResponse(
    Guid Id,
    Guid CampanhaId,
    string Tipo,
    string? Descricao,
    decimal? Valor,
    List<Guid> ProdutoIds,
    List<Guid> CategoriaIds,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
