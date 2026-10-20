namespace RSIV.Domain.Entities;

public class Cliente
{
    public Guid id { get; set; }
    public string cpf { get; set; } = string.Empty;
    public string nome { get; set; } = string.Empty;
    public DateTime created_at { get; set; }
    public DateTime updated_at { get; set; }
}
