namespace RSIV.Application.Campanhas.DTOs;

public record DesempenhoCampanhaResponse(
    int Gerados,
    int Utilizados,
    int Expirados,
    int ClientesContemplados,
    decimal TaxaUtilizacao);
