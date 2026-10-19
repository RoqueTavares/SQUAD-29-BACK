namespace RSIV.Domain.Entities;

public class GrupoLojas
{
    public Guid id { get; set; }
    public string nome { get; set; } = string.Empty;

    public ICollection<Loja> Lojas { get; set; } = [];
    public ICollection<Campanha> Campanhas { get; set; } = [];
}
