using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.TiposBeneficio.DTOs;

public record CriarTipoBeneficioRequest(
    [Required] [MaxLength(50)] string Codigo,
    [Required] [MaxLength(200)] string Nome,
    string? Descricao,
    [MaxLength(30)] string? UnidadeValor,
    bool Ativo = true
);
