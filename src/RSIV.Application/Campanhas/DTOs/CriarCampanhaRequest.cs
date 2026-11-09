namespace RSIV.Application.Campanhas.DTOs;

public record CriarCampanhaRequest(
    string Nome,
    DateTime DataInicio,
    DateTime DataFim,
    Guid GrupoLojasId,
    Guid TipoBeneficioId,
    List<Guid> LojaIds,
    List<Guid> CanalIds,
    // Quanto a campanha concede: porcentagem (tipo PERCENTUAL) ou valor em moeda (tipo MONETARIO).
    decimal? ValorBeneficio = null,
    // Teto do desconto em moeda (opcional). Ex.: 20% de desconto limitado a R$ 200,00.
    decimal? ValorMaximoDesconto = null
);
