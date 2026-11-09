namespace RSIV.Application.Campanhas.DTOs;

public record DesempenhoCampanhaResponse(
    int Gerados,
    int Utilizados,
    int Expirados,
    int ClientesContemplados,
    decimal TaxaUtilizacao);

public record DesempenhoPorStatusResponse(int Disponivel, int Utilizado, int Expirado, int Cancelado);

public record DesempenhoCampanhaItemResponse(
    Guid CampanhaId,
    string Nome,
    string Status,
    int Gerados,
    int Utilizados,
    int Expirados,
    int Cancelados,
    int ClientesContemplados,
    decimal TaxaUtilizacao,
    decimal DescontoTotal);

// Visão agregada do desempenho de vouchers. De/Ate filtram a geração do voucher e a data da compra (desconto).
public record DesempenhoResumoResponse(
    DateTime? De,
    DateTime? Ate,
    int TotalCampanhas,
    int Gerados,
    DesempenhoPorStatusResponse PorStatus,
    int ClientesContemplados,
    decimal TaxaUtilizacao,
    decimal DescontoTotal,
    IReadOnlyList<DesempenhoCampanhaItemResponse> TopCampanhas,
    IReadOnlyList<DesempenhoCampanhaItemResponse> PorCampanha);
