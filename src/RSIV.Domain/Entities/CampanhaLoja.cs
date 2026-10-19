namespace RSIV.Domain.Entities;

// PK composta (campanha_id, loja_id) — sem coluna id por convenção N:N
public class CampanhaLoja
{
    public Guid campanha_id { get; set; }
    public Guid loja_id { get; set; }

    public Campanha Campanha { get; set; } = null!;
    public Loja Loja { get; set; } = null!;
}
