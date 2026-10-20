namespace RSIV.Application.Auth;

public record LoginResult(string Token, string Perfil, DateTime ExpiresAt);
