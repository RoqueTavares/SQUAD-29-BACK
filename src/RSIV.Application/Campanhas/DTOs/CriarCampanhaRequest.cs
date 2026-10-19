namespace RSIV.Application.Campanhas.DTOs;

public record CriarCampanhaRequest(
    string Nome,
    DateTime DataInicio,
    DateTime DataFim,
    Guid GrupoLojasId,
    Guid TipoBeneficioId,
    List<Guid> LojaIds,
    List<Guid> CanalIds
);
