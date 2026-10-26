using Microsoft.AspNetCore.Http;

namespace RSIV.Api.Seguranca;

public static class CookiesAutenticacao
{
    public const string AccessToken = "access_token";
    public const string RefreshToken = "refresh_token";

    // O refresh token só é enviado ao endpoint de autenticação, reduzindo a superfície de exposição.
    public const string CaminhoAccessToken = "/";
    public const string CaminhoRefreshToken = "/api/v1/auth";

    public static CookieOptions Opcoes(string caminho, DateTimeOffset? expiraEm = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = caminho,
        Expires = expiraEm
    };
}
