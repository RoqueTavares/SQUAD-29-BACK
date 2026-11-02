using RSIV.Application.Vendas;
using RSIV.Infrastructure.Services;

namespace RSIV.Api.Workers;

// B30 — consome a fila e gera os vouchers fora do caminho da resposta da compra.
// Fica na Api (e não na Infrastructure) porque BackgroundService vem do framework ASP.NET Core.
public class GeracaoVoucherWorker(
    FilaGeracaoVoucher fila,
    IServiceScopeFactory scopeFactory,
    ILogger<GeracaoVoucherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var transacaoId in fila.Leitor.ReadAllAsync(stoppingToken))
            {
                try
                {
                    // Cada compra usa o próprio escopo (e o próprio DbContext).
                    using var scope = scopeFactory.CreateScope();
                    var gerador = scope.ServiceProvider.GetRequiredService<IGeradorVouchers>();
                    await gerador.GerarAsync(transacaoId, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    // Uma falha não derruba o worker nem as demais compras.
                    logger.LogError(ex, "Falha ao gerar vouchers da transação {TransacaoId}.", transacaoId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // encerramento normal da aplicação
        }
    }
}
