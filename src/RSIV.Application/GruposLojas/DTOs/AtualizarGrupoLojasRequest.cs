using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.GruposLojas.DTOs;

public record AtualizarGrupoLojasRequest(
    [MaxLength(200)]
    string? Nome
);