namespace RSIV.Domain.Campanhas;

public class TipoBeneficio
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = null!;
    public string Nome { get; set; } = null!;
    public string? Descricao { get; set; }
    public string? UnidadeValor { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Campanha> Campanhas { get; set; } = new List<Campanha>();
}
