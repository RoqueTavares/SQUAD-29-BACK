using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.GruposLojas.DTOs;

public record CriarGrupoLojasRequest(
    [Required]
    [MaxLength(200)]
    string Nome
);
