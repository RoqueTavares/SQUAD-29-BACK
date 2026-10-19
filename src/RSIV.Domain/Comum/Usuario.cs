namespace RSIV.Domain.Comum;

public class Usuario
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string SenhaHash { get; set; } = null!;
    public string Perfil { get; set; } = null!;
    public Guid? GrupoId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public GrupoLojas? Grupo { get; set; }
}
