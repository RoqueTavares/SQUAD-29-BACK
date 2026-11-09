using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.Usuarios.DTOs;

public record RedefinirSenhaRequest(
    [Required(ErrorMessage = "A nova senha é obrigatória.")]
    [MinLength(8, ErrorMessage = "A senha deve ter no mínimo 8 caracteres.")]
    [MaxLength(128, ErrorMessage = "A senha deve ter no máximo 128 caracteres.")]
    string NovaSenha
);
