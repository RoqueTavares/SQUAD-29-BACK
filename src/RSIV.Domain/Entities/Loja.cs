namespace RSIV.Domain.Entities;

public class Loja
{
    public Guid id { get; set; }
    public string nome { get; set; } = string.Empty;
    public Guid grupo_lojas_id { get; set; }

    public GrupoLojas GrupoLojas { get; set; } = null!;
    public ICollection<CampanhaLoja> CampanhaLojas { get; set; } = [];
}
