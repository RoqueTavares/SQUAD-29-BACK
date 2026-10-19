using RSIV.Domain.Enums;

namespace RSIV.Domain.Entities;

public class Usuario
{
    public Guid id { get; set; }
    public string email { get; set; } = string.Empty;
    public string senha_hash { get; set; } = string.Empty;
    public PerfilUsuario perfil { get; set; }
    public Guid? grupo_id { get; set; }
}
