using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.Canais.DTOs;

// TODO: valores de Status em definição pelo time
public record CriarCanalRequest(
    [Required] [MaxLength(200)] string Nome,
    [Required] [MaxLength(30)] string Status
);
