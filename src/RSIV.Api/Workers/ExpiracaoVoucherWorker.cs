using RSIV.Application.Vouchers;
using RSIV.Domain;

namespace RSIV.Api.Workers;

// BackgroundService que expira vouchers vencidos a cada 15 minutos, gravando a
// transição em Voucher_Historico com origem sistema.
public class ExpiracaoVoucherWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ExpiracaoVoucherWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo);
        try
        {
            do
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    // Rotina interna: atravessa os tenants; o histórico/log gravados levam o tenant do próprio voucher.
                    scope.ServiceProvider.GetRequiredService<ITenantContext>().UsarSistema();
                    var service = scope.ServiceProvider.GetRequiredService<IVoucherStatusService>();
                    var expirados = await service.ExpirarVencidosAsync(stoppingToken);
                    if (expirados > 0)
                        logger.LogInformation("Expiração automática: {Count} voucher(s) expirado(s).", expirados);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Falha na rodada de expiração de vouchers.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // encerramento normal da aplicação
        }
    }
}
