using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.TiposBeneficio.DTOs;

public record AtualizarTipoBeneficioRequest(
    [MaxLength(200)] string? Nome,
    string? Descricao,
    [MaxLength(30)] string? UnidadeValor,
    bool? Ativo
);
