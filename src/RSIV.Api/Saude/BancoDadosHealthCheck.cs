using Microsoft.Extensions.Diagnostics.HealthChecks;
using RSIV.Infrastructure.Data;

namespace RSIV.Api.Saude;

// Pronto para receber tráfego somente quando o banco responde. O detalhe da exceção não é exposto ao cliente.
public class BancoDadosHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Banco de dados inacessível.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Falha ao consultar o banco de dados.", ex);
        }
    }
}
