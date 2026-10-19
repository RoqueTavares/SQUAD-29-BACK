namespace RSIV.Domain.Comum;

public static class EmailNormalizador
{
    public static string Normalizar(string email) => email.Trim().ToLowerInvariant();
}
