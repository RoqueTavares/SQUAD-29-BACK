using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.Lojas.DTOs;

// TODO: valores de Status em definição pelo time
public record CriarLojaRequest(
    [Required] Guid GrupoId,
    [Required] [MaxLength(200)] string Nome,
    [MaxLength(18)] string? Cnpj,
    [Required] [MaxLength(30)] string Status
);
