using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Vendas;

namespace RSIV.Domain.Campanhas;

public class Voucher
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = null!;
    public Guid CampanhaId { get; set; }
    public Guid ClienteId { get; set; }
    public StatusVoucher Status { get; set; } = StatusVoucher.Disponivel;
    public DateTime DataGeracao { get; set; }
    public DateTime? DataFimValidade { get; set; }
    public DateTime? DataUtilizacao { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Campanha Campanha { get; set; } = null!;
    public Cliente Cliente { get; set; } = null!;
    public ICollection<VoucherHistorico> Historico { get; set; } = new List<VoucherHistorico>();
    public ICollection<TransacaoCompra> Transacoes { get; set; } = new List<TransacaoCompra>();
}
