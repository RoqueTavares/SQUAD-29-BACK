namespace RSIV.Application.Vouchers;

// Serviço que encapsula a regra de status derivado do voucher.
// Usado por B31 (consulta), B34 (histórico), B37 (validação), B38 (expiração).
public interface IVoucherStatusService
{
    // Devolve o status efetivo do voucher (pode derivar Expirado a partir de Disponivel + validade).
    string CalcularStatus(string statusGravado, DateTime? dataValidade);

    // Expirar em lote: marca como Expirado vouchers Disponíveis vencidos que ainda não têm registro
    // de expiração no histórico. Retorna o número de vouchers expirados.
    Task<int> ExpirarVencidosAsync(CancellationToken ct = default);
}
