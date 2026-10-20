using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.Canais.DTOs;

// TODO: valores de Status em definição pelo time
public record AtualizarCanalRequest(
    [MaxLength(200)] string? Nome,
    [MaxLength(30)] string? Status
);
