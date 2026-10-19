using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Application.Usuarios;

public interface IUsuarioService
{
    Task<UsuarioResponse> CriarAsync(CriarUsuarioRequest request);
    Task<PagedResult<UsuarioResponse>> ListarAsync(int page, int pageSize, PerfilUsuario? perfil);
    Task<UsuarioResponse> ObterPorIdAsync(Guid id);
    Task<UsuarioResponse> AtualizarAsync(Guid id, AtualizarUsuarioRequest request);
    Task ExcluirAsync(Guid id, Guid usuarioLogadoId);
}
