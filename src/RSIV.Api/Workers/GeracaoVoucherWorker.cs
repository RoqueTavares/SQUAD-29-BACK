using RSIV.Application.Vendas;
using RSIV.Infrastructure.Services;

namespace RSIV.Api.Workers;

// B30 — consulta a tabela de jobs e gera os vouchers fora do caminho da resposta da compra.
// Fica na Api (e não na Infrastructure) porque BackgroundService vem do framework ASP.NET Core.
public class GeracaoVoucherWorker(
    IProcessadorJobsVoucher processador,
    FilaVouchersOptions opcoes,
    ILogger<GeracaoVoucherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(opcoes.IntervaloPollingSegundos));
        try
        {
            do
            {
                try
                {
                    await processador.ProcessarPendentesAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    // Uma rodada com erro não derruba o worker; a próxima tenta de novo.
                    logger.LogError(ex, "Falha na rodada de geração de vouchers.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // encerramento normal da aplicação
        }
    }
}
