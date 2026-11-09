using RSIV.Domain.Enums;

namespace RSIV.Application.Campanhas.DTOs;

public record CampanhaResponse(
    Guid Id,
    string Nome,
    DateTime DataInicio,
    DateTime DataFim,
    string Status,
    Guid GrupoLojasId,
    Guid TipoBeneficioId,
    List<Guid> LojaIds,
    List<Guid> CanalIds,
    DateTime? DataPublicacao,
    SituacaoCampanha Situacao,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    decimal? ValorBeneficio,
    string? JustificativaRejeicao = null,
    decimal? ValorMaximoDesconto = null
);
