using RSIV.Domain.Campanhas;

namespace RSIV.Domain.Comum;

public class GrupoLojas : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
    public ICollection<Loja> Lojas { get; set; } = new List<Loja>();
    public ICollection<Campanha> Campanhas { get; set; } = new List<Campanha>();
}
