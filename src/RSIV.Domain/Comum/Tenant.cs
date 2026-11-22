namespace RSIV.Domain.Comum;

// Organização (cliente da plataforma) dona de um conjunto isolado de dados.
public class Tenant
{
    // Tenant criado pela migration para abrigar os dados anteriores ao multi-tenant.
    public static readonly Guid PadraoId = new("00000000-0000-0000-0000-00000000a001");

    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public bool Ativo { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
