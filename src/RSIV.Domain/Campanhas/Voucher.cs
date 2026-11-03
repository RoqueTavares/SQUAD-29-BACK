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
    // Compra que originou o voucher (geração automática, B30). Nulo em vouchers criados por outros meios.
    public Guid? TransacaoOrigemId { get; set; }
    public string Status { get; set; } = null!;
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

    // Validade do voucher: fim da validade das restrições, se houver; senão o fim da campanha.
    // Datas sem hora valem até o fim do dia.
    public static DateTime CalcularValidade(Campanha campanha)
    {
        var fim = campanha.Restricao?.DataFimValidade ?? campanha.DataFim;
        if (fim.TimeOfDay == TimeSpan.Zero)
            fim = fim.Date.AddDays(1).AddTicks(-1);
        return DateTime.SpecifyKind(fim, DateTimeKind.Utc);
    }
}
