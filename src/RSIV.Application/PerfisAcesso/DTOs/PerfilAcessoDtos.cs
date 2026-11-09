using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.PerfisAcesso.DTOs;

public record PermissaoResponse(string Codigo, string Grupo, string Descricao);

// Id nulo = perfil de sistema (Administrador/Gestor), definido em código e imutável.
public record PerfilAcessoResponse(
    Guid? Id,
    string Nome,
    string? Descricao,
    bool Sistema,
    IReadOnlyList<string> Permissoes,
    int TotalUsuarios,
    DateTime? UpdatedAt);

public record SalvarPerfilAcessoRequest(
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [MaxLength(100, ErrorMessage = "O nome deve ter no máximo 100 caracteres.")]
    string Nome,

    [MaxLength(500, ErrorMessage = "A descrição deve ter no máximo 500 caracteres.")]
    string? Descricao,

    [Required(ErrorMessage = "Informe as permissões do perfil.")]
    List<string> Permissoes);
