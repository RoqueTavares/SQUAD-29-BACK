namespace RSIV.Domain.Entities;

// PK composta (campanha_id, canal_id) — sem coluna id por convenção N:N
public class CampanhaCanal
{
    public Guid campanha_id { get; set; }
    public Guid canal_id { get; set; }

    public Campanha Campanha { get; set; } = null!;
    public Canal Canal { get; set; } = null!;
}
