namespace RSIV.Application.Auth;

public record UsuarioAutenticado(Guid Id, string Nome, string Email, string Perfil);

public record LoginResult(UsuarioAutenticado Usuario, DateTime AccessTokenExpiraEm);

public record SessaoAutenticada(
    LoginResult Resultado,
    string AccessToken,
    string RefreshToken,
    DateTime RefreshTokenExpiraEm);
