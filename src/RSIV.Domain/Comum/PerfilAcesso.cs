namespace RSIV.Domain.Comum;

public class PerfilAcesso : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string? Descricao { get; set; }
    public List<string> Permissoes { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Usuario> Usuarios { get; set; } = [];
}
