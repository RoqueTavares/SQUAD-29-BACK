using RSIV.Domain.Comum;
using RSIV.Domain.Enums;

namespace RSIV.Domain.Campanhas;

public class VoucherHistorico
{
    public Guid Id { get; set; }
    public Guid VoucherId { get; set; }
    public Guid? UsuarioId { get; set; }
    public StatusVoucher? StatusAnterior { get; set; }
    public StatusVoucher StatusNovo { get; set; }
    public DateTime DataEvento { get; set; }

    /// <summary>Origem da alteração (ex.: Sistema, Administrador, API).</summary>
    public string Origem { get; set; } = "Sistema";

    public string? Observacao { get; set; }

    public Voucher Voucher { get; set; } = null!;
    public Usuario? Usuario { get; set; }
}
