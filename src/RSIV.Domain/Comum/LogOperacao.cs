namespace RSIV.Domain.Comum;

public class LogOperacao : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public string Operacao { get; set; } = null!;
    public string Entidade { get; set; } = null!;
    public Guid? EntidadeId { get; set; }
    public DateTime DataOperacao { get; set; }
    public string? Detalhes { get; set; }

    public Usuario? Usuario { get; set; }
}
