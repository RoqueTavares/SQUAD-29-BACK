using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.Lojas.DTOs;

// TODO: valores de Status em definição pelo time
public record AtualizarLojaRequest(
    [MaxLength(200)] string? Nome,
    [MaxLength(18)] string? Cnpj,
    [MaxLength(30)] string? Status
);
