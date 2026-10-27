namespace RSIV.Application.Auth;

public interface IAuthService
{
    Task<SessaoAutenticada?> LoginAsync(LoginCommand command);
    Task<SessaoAutenticada> RenovarAsync(string refreshToken);
    Task RevogarAsync(string? refreshToken);
    Task<UsuarioAutenticado?> ObterUsuarioAsync(Guid usuarioId);
}
