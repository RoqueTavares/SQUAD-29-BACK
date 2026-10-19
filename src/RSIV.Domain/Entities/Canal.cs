namespace RSIV.Domain.Entities;

public class Canal
{
    public Guid id { get; set; }
    public string nome { get; set; } = string.Empty;

    public ICollection<CampanhaCanal> CampanhaCanais { get; set; } = [];
}
