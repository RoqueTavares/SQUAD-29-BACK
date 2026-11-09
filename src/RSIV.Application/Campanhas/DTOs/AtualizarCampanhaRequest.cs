namespace RSIV.Application.Campanhas.DTOs;

public record AtualizarCampanhaRequest(
    string? Nome,
    DateTime? DataInicio,
    DateTime? DataFim,
    Guid? GrupoLojasId,
    Guid? TipoBeneficioId,
    List<Guid>? LojaIds,
    List<Guid>? CanalIds,
    decimal? ValorBeneficio = null,
    decimal? ValorMaximoDesconto = null
);
