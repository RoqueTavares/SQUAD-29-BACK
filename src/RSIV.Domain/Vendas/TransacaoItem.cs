namespace RSIV.Domain.Vendas;

public class TransacaoItem : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid TransacaoId { get; set; }
    public Guid ProdutoId { get; set; }
    public Guid? CategoriaId { get; set; }
    public string? Descricao { get; set; }
    public int Quantidade { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal ValorTotal { get; set; }

    public TransacaoCompra Transacao { get; set; } = null!;
}
