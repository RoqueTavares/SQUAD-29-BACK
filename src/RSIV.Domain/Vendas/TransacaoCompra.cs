using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;

namespace RSIV.Domain.Vendas;

public class TransacaoCompra : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid VendaId { get; set; }
    public Guid ClienteId { get; set; }
    public Guid LojaId { get; set; }
    public Guid CanalId { get; set; }
    public Guid? VoucherId { get; set; }
    public decimal ValorTotal { get; set; }
    public decimal ValorDesconto { get; set; }
    // Código digitado no checkout, mesmo quando rejeitado, e o motivo da rejeição.
    public string? CodigoVoucherInformado { get; set; }
    public string? MotivoRejeicaoVoucher { get; set; }
    public string Status { get; set; } = null!;
    public string ResultadoVoucher { get; set; } = null!;
    public DateTime DataCompra { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Cliente Cliente { get; set; } = null!;
    public Loja Loja { get; set; } = null!;
    public Canal Canal { get; set; } = null!;
    public Voucher? Voucher { get; set; }
    public ICollection<TransacaoItem> Itens { get; set; } = new List<TransacaoItem>();
}
