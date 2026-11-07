namespace RSIV.Domain.Comum;

public static class OperacaoLog
{
    // Campanhas
    public const string CampanhaCriada = "CAMPANHA_CRIADA";
    public const string CampanhaEditada = "CAMPANHA_EDITADA";
    public const string CampanhaPublicada = "CAMPANHA_PUBLICADA";
    public const string CampanhaAprovada = "CAMPANHA_APROVADA";
    public const string CampanhaRejeitada = "CAMPANHA_REJEITADA";
    public const string CampanhaAtivada = "CAMPANHA_ATIVADA";
    public const string CampanhaInativada = "CAMPANHA_INATIVADA";

    // Vouchers
    public const string VoucherGerado = "VOUCHER_GERADO";
    public const string VoucherUtilizado = "VOUCHER_UTILIZADO";
    public const string VoucherExpirado = "VOUCHER_EXPIRADO";
    public const string VoucherCancelado = "VOUCHER_CANCELADO";
}
