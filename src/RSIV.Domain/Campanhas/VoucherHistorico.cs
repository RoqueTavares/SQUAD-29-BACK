using RSIV.Domain.Comum;

namespace RSIV.Domain.Campanhas;

public class VoucherHistorico
{
    public Guid Id { get; set; }
    public Guid VoucherId { get; set; }
    public Guid? UsuarioId { get; set; }
    public string? StatusAnterior { get; set; }
    public string StatusNovo { get; set; } = null!;
    public DateTime DataAlteracao { get; set; }
    public string? Observacao { get; set; }

    public Voucher Voucher { get; set; } = null!;
    public Usuario? Usuario { get; set; }
}
