namespace RSIV.Application.Campanhas.DTOs;

public record SalvarRegraRequest(
    string Tipo,
    string? Descricao,
    decimal? Valor,
    List<Guid>? ProdutoIds,
    List<Guid>? CategoriaIds
);
