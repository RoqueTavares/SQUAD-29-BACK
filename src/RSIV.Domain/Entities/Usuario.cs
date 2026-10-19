using RSIV.Domain.Enums;

namespace RSIV.Domain.Entities;

public class Usuario
{
    public Guid id { get; set; }
    public string nome { get; set; } = string.Empty;
    public string email { get; set; } = string.Empty;
    public string senha_hash { get; set; } = string.Empty;
    public PerfilUsuario perfil { get; set; }
    public Guid? grupo_id { get; set; }
    public DateTime created_at { get; set; }
    public DateTime updated_at { get; set; }

    public static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
}
