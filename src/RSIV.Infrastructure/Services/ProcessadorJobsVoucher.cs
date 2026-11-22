using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RSIV.Application.Vendas;
using RSIV.Domain;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B30 — processa os jobs da tabela Job_Geracao_Voucher fora do caminho da compra.
// Cada job é reivindicado com concorrência otimista (versao): se dois workers pegarem o mesmo,
// só um processa. A geração é idempotente, então um reprocessamento após queda não duplica vouchers.
public class ProcessadorJobsVoucher(
    IServiceScopeFactory scopeFactory,
    FilaVouchersOptions opcoes,
    ILogger<ProcessadorJobsVoucher> logger) : IProcessadorJobsVoucher
{
    private const int TamanhoMaximoErro = 1000;

    public async Task<int> ProcessarPendentesAsync(CancellationToken ct = default)
    {
        List<(Guid Id, Guid TenantId)> jobs;
        using (var scope = scopeFactory.CreateScope())
        {
            // O worker atravessa tenants; cada job é executado depois dentro do seu próprio tenant.
            scope.ServiceProvider.GetRequiredService<ITenantContext>().UsarSistema();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var agora = DateTime.UtcNow;
            var encontrados = await db.JobsGeracaoVoucher
                .AsNoTracking()
                .Where(PredicadoDisponivel(agora))
                .OrderBy(j => j.ProximaTentativaEm)
                .Select(j => new { j.Id, j.TenantId })
                .Take(opcoes.LoteTamanho)
                .ToListAsync(ct);
            jobs = encontrados.Select(j => (j.Id, j.TenantId)).ToList();
        }

        var concluidos = 0;
        foreach (var (id, tenantId) in jobs)
        {
            if (await ProcessarJobAsync(id, tenantId, ct))
                concluidos++;
        }

        return concluidos;
    }

    private async Task<bool> ProcessarJobAsync(Guid jobId, Guid tenantId, CancellationToken ct)
    {
        var transacaoId = await ReivindicarAsync(jobId, ct);
        if (transacaoId is null)
            return false;

        try
        {
            using var scope = scopeFactory.CreateScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Definir(tenantId);
            var gerador = scope.ServiceProvider.GetRequiredService<IGeradorVouchers>();
            await gerador.GerarAsync(transacaoId.Value, ct);

            await AtualizarAsync(jobId, job =>
            {
                job.Status = StatusJobGeracao.Concluido;
                job.ConcluidoEm = DateTime.UtcNow;
                job.UltimoErro = null;
            }, ct);
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao gerar vouchers do job {JobId} (transação {TransacaoId}).", jobId, transacaoId);
            await RegistrarFalhaAsync(jobId, ex, ct);
            return false;
        }
    }

    // Marca o job como Processando e devolve a transação; null se outro worker já o pegou.
    private async Task<Guid?> ReivindicarAsync(Guid jobId, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        scope.ServiceProvider.GetRequiredService<ITenantContext>().UsarSistema();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var agora = DateTime.UtcNow;

        var job = await db.JobsGeracaoVoucher
            .Where(PredicadoDisponivel(agora))
            .FirstOrDefaultAsync(j => j.Id == jobId, ct);
        if (job is null)
            return null;

        job.Status = StatusJobGeracao.Processando;
        job.Versao++;
        job.ProximaTentativaEm = agora.AddSeconds(opcoes.ConcessaoSegundos);

        try
        {
            await db.SaveChangesAsync(ct);
            return job.TransacaoId;
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogDebug("Job {JobId} já foi reivindicado por outro worker.", jobId);
            return null;
        }
    }

    private async Task RegistrarFalhaAsync(Guid jobId, Exception erro, CancellationToken ct)
    {
        try
        {
            await AtualizarAsync(jobId, job =>
            {
                job.Tentativas++;
                job.UltimoErro = Truncar(erro.Message);

                if (job.Tentativas >= opcoes.MaxTentativas)
                {
                    job.Status = StatusJobGeracao.Falhou;
                }
                else
                {
                    job.Status = StatusJobGeracao.Pendente;
                    job.ProximaTentativaEm = DateTime.UtcNow.Add(EsperaAte(job.Tentativas));
                }
            }, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Sem registro gravado o job volta a ser pego quando a concessão expirar.
            logger.LogError(ex, "Não foi possível registrar a falha do job {JobId}.", jobId);
        }
    }

    private async Task AtualizarAsync(Guid jobId, Action<JobGeracaoVoucher> alterar, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        scope.ServiceProvider.GetRequiredService<ITenantContext>().UsarSistema();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var job = await db.JobsGeracaoVoucher.FirstAsync(j => j.Id == jobId, ct);
        alterar(job);
        await db.SaveChangesAsync(ct);
    }

    // Pendente vencido, ou Processando com a concessão expirada (worker que caiu no meio).
    private static Expression<Func<JobGeracaoVoucher, bool>> PredicadoDisponivel(DateTime agora) =>
        j => (j.Status == StatusJobGeracao.Pendente || j.Status == StatusJobGeracao.Processando)
             && j.ProximaTentativaEm <= agora;

    private TimeSpan EsperaAte(int tentativas)
    {
        var segundos = opcoes.EsperaBaseSegundos * Math.Pow(2, tentativas - 1);
        return TimeSpan.FromSeconds(Math.Min(segundos, opcoes.EsperaMaximaSegundos));
    }

    private static string Truncar(string texto) =>
        texto.Length <= TamanhoMaximoErro ? texto : texto[..TamanhoMaximoErro];
}
