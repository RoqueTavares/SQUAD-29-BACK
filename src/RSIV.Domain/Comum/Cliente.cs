using RSIV.Domain.Campanhas;
using RSIV.Domain.Vendas;

namespace RSIV.Domain.Comum;

public class Cliente : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public string Cpf { get; set; } = null!;
    public string Nome { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Usuario? Usuario { get; set; }
    public ICollection<Voucher> Vouchers { get; set; } = new List<Voucher>();
    public ICollection<TransacaoCompra> Transacoes { get; set; } = new List<TransacaoCompra>();
}
