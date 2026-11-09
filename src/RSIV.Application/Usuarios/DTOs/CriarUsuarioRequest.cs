using System.ComponentModel.DataAnnotations;
using RSIV.Domain.Enums;

namespace RSIV.Application.Usuarios.DTOs;

public record CriarUsuarioRequest(
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [MaxLength(150, ErrorMessage = "O nome deve ter no máximo 150 caracteres.")]
    string Nome,

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail em formato inválido.")]
    [MaxLength(254, ErrorMessage = "O e-mail deve ter no máximo 254 caracteres.")]
    string Email,

    [Required(ErrorMessage = "A senha é obrigatória.")]
    [MinLength(8, ErrorMessage = "A senha deve ter no mínimo 8 caracteres.")]
    [MaxLength(128, ErrorMessage = "A senha deve ter no máximo 128 caracteres.")]
    string Senha,

    [Required(ErrorMessage = "O perfil é obrigatório (Administrador, Gestor ou Personalizado).")]
    PerfilUsuario? Perfil,

    Guid? GrupoId,

    Guid? PerfilAcessoId = null,

    // Obrigatório (e somente permitido) para o perfil Cliente: vincula o login ao cadastro do cliente.
    Guid? ClienteId = null
);
