namespace RSIV.Domain.Entities;

public class Campanha
{
    public Guid id { get; set; }
    public string nome { get; set; } = string.Empty;
    public DateTime data_inicio { get; set; }
    public DateTime data_fim { get; set; }
    public string status { get; set; } = string.Empty;
    public Guid grupo_lojas_id { get; set; }
    public Guid tipo_beneficio_id { get; set; }
    public DateTime created_at { get; set; }
    public DateTime updated_at { get; set; }

    public GrupoLojas GrupoLojas { get; set; } = null!;
    public TipoBeneficio TipoBeneficio { get; set; } = null!;
    public ICollection<CampanhaLoja> CampanhaLojas { get; set; } = [];
    public ICollection<CampanhaCanal> CampanhaCanais { get; set; } = [];
}
