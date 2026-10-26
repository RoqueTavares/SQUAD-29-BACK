namespace RSIV.Application.Campanhas.DTOs;

public record SalvarRestricaoRequest(
    decimal? ValorMinimo,
    int? LimiteUsoCliente,
    DateTime? DataInicioValidade,
    DateTime? DataFimValidade,
    List<Guid>? Canais
);
