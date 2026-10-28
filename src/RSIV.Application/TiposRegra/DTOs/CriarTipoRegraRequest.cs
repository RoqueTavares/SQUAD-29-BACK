using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.TiposRegra.DTOs;

public record CriarTipoRegraRequest(
    [Required] [MaxLength(50)] string Codigo,
    [Required] [MaxLength(200)] string Nome,
    string? Descricao,
    bool Ativo = true
);
