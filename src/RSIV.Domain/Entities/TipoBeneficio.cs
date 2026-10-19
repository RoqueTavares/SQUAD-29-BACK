namespace RSIV.Domain.Entities;

public class TipoBeneficio
{
    public Guid id { get; set; }
    public string nome { get; set; } = string.Empty;

    public ICollection<Campanha> Campanhas { get; set; } = [];
}
