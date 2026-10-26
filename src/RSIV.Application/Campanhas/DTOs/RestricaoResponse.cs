namespace RSIV.Application.Campanhas.DTOs;

public record CanalRestricaoResponse(Guid Id, string Nome);

public record RestricaoResponse(
    Guid CampanhaId,
    decimal? ValorMinimo,
    int? LimiteUsoCliente,
    DateTime? DataInicioValidade,
    DateTime? DataFimValidade,
    List<CanalRestricaoResponse> Canais
);
