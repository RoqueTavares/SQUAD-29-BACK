using RSIV.Application.PerfisAcesso.DTOs;
using RSIV.Application.Usuarios;

namespace RSIV.Application.PerfisAcesso;

public interface IPerfilAcessoService
{
    IReadOnlyList<PermissaoResponse> ListarPermissoes();
    Task<IReadOnlyList<PerfilAcessoResponse>> ListarAsync();
    Task<PerfilAcessoResponse> CriarAsync(SalvarPerfilAcessoRequest request, AtorUsuario ator);
    Task<PerfilAcessoResponse> AtualizarAsync(Guid id, SalvarPerfilAcessoRequest request, AtorUsuario ator);
    Task ExcluirAsync(Guid id, AtorUsuario ator);
}
