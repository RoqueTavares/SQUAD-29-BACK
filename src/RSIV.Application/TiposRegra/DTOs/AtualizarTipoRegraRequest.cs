using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.TiposRegra.DTOs;

public record AtualizarTipoRegraRequest(
    [MaxLength(200)] string? Nome,
    string? Descricao,
    bool? Ativo
);
