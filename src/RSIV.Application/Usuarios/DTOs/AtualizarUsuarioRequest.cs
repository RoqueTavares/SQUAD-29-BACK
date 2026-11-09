using System.ComponentModel.DataAnnotations;
using RSIV.Domain.Enums;

namespace RSIV.Application.Usuarios.DTOs;

public record AtualizarUsuarioRequest(
    [MaxLength(150, ErrorMessage = "O nome deve ter no máximo 150 caracteres.")]
    string? Nome,

    [EmailAddress(ErrorMessage = "E-mail em formato inválido.")]
    [MaxLength(254, ErrorMessage = "O e-mail deve ter no máximo 254 caracteres.")]
    string? Email,

    [MinLength(8, ErrorMessage = "A senha deve ter no mínimo 8 caracteres.")]
    [MaxLength(128, ErrorMessage = "A senha deve ter no máximo 128 caracteres.")]
    string? Senha,

    PerfilUsuario? Perfil,

    Guid? GrupoId,

    bool? Ativo = null,

    Guid? PerfilAcessoId = null
);
