using RSIV.Domain.Enums;

namespace RSIV.Application.Usuarios.DTOs;

public record UsuarioResponse(
    Guid Id,
    string Nome,
    string Email,
    PerfilUsuario Perfil,
    Guid? GrupoId,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    bool Ativo,
    Guid? PerfilAcessoId,
    string? PerfilAcessoNome,
    IReadOnlyList<string> Permissoes,
    Guid? ClienteId = null
);
