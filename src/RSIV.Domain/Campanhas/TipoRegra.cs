namespace RSIV.Domain.Campanhas;

public class TipoRegra
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = null!;
    public string Nome { get; set; } = null!;
    public string? Descricao { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<CampanhaRegra> Regras { get; set; } = new List<CampanhaRegra>();
    public ICollection<CampoParametro> CamposParametro { get; set; } = new List<CampoParametro>();
}
