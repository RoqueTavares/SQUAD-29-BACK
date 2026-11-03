namespace RSIV.Domain.Comum;

public class ChaveApi
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Hash { get; set; } = null!;
    public bool Ativo { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
