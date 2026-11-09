using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Application.Usuarios;

public interface IUsuarioService
{
    Task<UsuarioResponse> CriarAsync(CriarUsuarioRequest request, AtorUsuario ator);
    Task<PagedResult<UsuarioResponse>> ListarAsync(int page, int pageSize, PerfilUsuario? perfil, string? busca = null, bool? ativo = null);
    Task<UsuarioResponse> ObterPorIdAsync(Guid id);
    Task<UsuarioResponse> AtualizarAsync(Guid id, AtualizarUsuarioRequest request, AtorUsuario ator);
    Task RedefinirSenhaAsync(Guid id, RedefinirSenhaRequest request, AtorUsuario ator);
    Task ExcluirAsync(Guid id, AtorUsuario ator);
}
