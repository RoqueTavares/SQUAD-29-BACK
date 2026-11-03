namespace RSIV.Domain.Enums;

/// <summary>
/// Situação do voucher durante seu ciclo de vida.
/// </summary>
/// <remarks>
/// Os valores são persistidos como texto na coluna <c>status</c>.
/// </remarks>
public enum StatusVoucher
{
    /// <summary>Voucher gerado e disponível para utilização.</summary>
    Disponivel = 0,

    /// <summary>Voucher utilizado em uma compra.</summary>
    Utilizado = 1,

    /// <summary>Voucher expirado pelo prazo de validade.</summary>
    Expirado = 2,

    /// <summary>Voucher cancelado administrativamente.</summary>
    Cancelado = 3
}
