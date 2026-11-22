using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RSIV.Application.Vendas;
using RSIV.Domain;
using RSIV.Domain.Comum;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Vendas;

public class ProcessadorJobsVoucherTests
{
    [Fact]
    public async Task Processa_job_pendente_gera_os_vouchers_e_marca_como_concluido()
    {
        var provedor = NovoProvedor(new FilaVouchersOptions());
        var transacaoId = await SemearCompraAsync(provedor);
        var jobId = await CriarJobAsync(provedor, transacaoId, DateTime.UtcNow.AddMinutes(-1));

        var concluidos = await NovoProcessador(provedor, new FilaVouchersOptions()).ProcessarPendentesAsync();

        Assert.Equal(1, concluidos);
        await Consultar(provedor, async db =>
        {
            var job = await db.JobsGeracaoVoucher.AsNoTracking().SingleAsync(j => j.Id == jobId);
            Assert.Equal(StatusJobGeracao.Concluido, job.Status);
            Assert.NotNull(job.ConcluidoEm);
            Assert.Null(job.UltimoErro);
            Assert.Equal(1, await db.Vouchers.CountAsync(v => v.TransacaoOrigemId == transacaoId));
        });
    }

    [Fact]
    public async Task Falha_reagenda_com_espera_e_apos_o_limite_de_tentativas_marca_como_falhou()
    {
        var opcoes = new FilaVouchersOptions { MaxTentativas = 2, EsperaBaseSegundos = 60 };
        var provedor = NovoProvedor(opcoes, new GeradorQueFalha());
        var transacaoId = await SemearCompraAsync(provedor);
        var jobId = await CriarJobAsync(provedor, transacaoId, DateTime.UtcNow.AddMinutes(-1));
        var processador = NovoProcessador(provedor, opcoes);

        Assert.Equal(0, await processador.ProcessarPendentesAsync());
        await Consultar(provedor, async db =>
        {
            var job = await db.JobsGeracaoVoucher.AsNoTracking().SingleAsync(j => j.Id == jobId);
            Assert.Equal(StatusJobGeracao.Pendente, job.Status);
            Assert.Equal(1, job.Tentativas);
            Assert.Equal("falha simulada", job.UltimoErro);
            Assert.True(job.ProximaTentativaEm > DateTime.UtcNow.AddSeconds(30));
        });

        await VencerAsync(provedor, jobId);
        Assert.Equal(0, await processador.ProcessarPendentesAsync());
        await Consultar(provedor, async db =>
        {
            var job = await db.JobsGeracaoVoucher.AsNoTracking().SingleAsync(j => j.Id == jobId);
            Assert.Equal(StatusJobGeracao.Falhou, job.Status);
            Assert.Equal(2, job.Tentativas);
        });

        // Job em Falhou não é mais pego.
        await VencerAsync(provedor, jobId);
        Assert.Equal(0, await processador.ProcessarPendentesAsync());
    }

    [Fact]
    public async Task Job_com_concessao_expirada_e_retomado_por_outro_worker()
    {
        var provedor = NovoProvedor(new FilaVouchersOptions());
        var transacaoId = await SemearCompraAsync(provedor);
        var jobId = await CriarJobAsync(provedor, transacaoId, DateTime.UtcNow.AddMinutes(-10), StatusJobGeracao.Processando);

        Assert.Equal(1, await NovoProcessador(provedor, new FilaVouchersOptions()).ProcessarPendentesAsync());
        await Consultar(provedor, async db =>
        {
            var job = await db.JobsGeracaoVoucher.AsNoTracking().SingleAsync(j => j.Id == jobId);
            Assert.Equal(StatusJobGeracao.Concluido, job.Status);
        });
    }

    [Fact]
    public async Task Job_reivindicado_por_outro_worker_com_concessao_valida_nao_e_processado()
    {
        var provedor = NovoProvedor(new FilaVouchersOptions());
        var transacaoId = await SemearCompraAsync(provedor);
        await CriarJobAsync(provedor, transacaoId, DateTime.UtcNow.AddMinutes(5), StatusJobGeracao.Processando);

        Assert.Equal(0, await NovoProcessador(provedor, new FilaVouchersOptions()).ProcessarPendentesAsync());
        await Consultar(provedor, async db =>
        {
            Assert.Equal(0, await db.Vouchers.CountAsync());
        });
    }

    private static ServiceProvider NovoProvedor(FilaVouchersOptions opcoes, IGeradorVouchers? geradorFake = null)
    {
        // O nome do banco é fixo por provedor: o lambda roda a cada DbContext criado.
        var nomeBanco = $"jobs-{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(nomeBanco));
        // Cada escopo nasce no tenant padrão (como o escopo de uma requisição); o processador troca para
        // modo sistema / tenant do job por conta própria.
        services.AddScoped<ITenantContext>(_ =>
        {
            var tenant = new TenantContext();
            tenant.Definir(Tenant.PadraoId);
            return tenant;
        });
        services.AddScoped<IGeradorVouchers>(sp => geradorFake ?? new GeradorVouchers(
            sp.GetRequiredService<AppDbContext>(), CenarioVendas.NovoMotor(), NullLogger<GeradorVouchers>.Instance));
        services.AddSingleton(opcoes);
        return services.BuildServiceProvider();
    }

    private static ProcessadorJobsVoucher NovoProcessador(IServiceProvider provedor, FilaVouchersOptions opcoes) =>
        new(provedor.GetRequiredService<IServiceScopeFactory>(), opcoes, NullLogger<ProcessadorJobsVoucher>.Instance);

    private static async Task<Guid> SemearCompraAsync(IServiceProvider provedor)
    {
        using var scope = provedor.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cenario = await CenarioVendas.SemearAsync(db);
        return await CenarioVendas.SemearTransacaoAsync(db, cenario, 100m, (Guid.NewGuid(), null, 1, 100m));
    }

    private static async Task<Guid> CriarJobAsync(
        IServiceProvider provedor, Guid transacaoId, DateTime proximaTentativaEm, StatusJobGeracao status = StatusJobGeracao.Pendente)
    {
        using var scope = provedor.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var job = new JobGeracaoVoucher
        {
            Id = Guid.NewGuid(),
            TransacaoId = transacaoId,
            Status = status,
            ProximaTentativaEm = proximaTentativaEm,
            CriadoEm = DateTime.UtcNow
        };
        db.JobsGeracaoVoucher.Add(job);
        await db.SaveChangesAsync();
        return job.Id;
    }

    private static async Task VencerAsync(IServiceProvider provedor, Guid jobId)
    {
        using var scope = provedor.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var job = await db.JobsGeracaoVoucher.SingleAsync(j => j.Id == jobId);
        job.ProximaTentativaEm = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }

    private static async Task Consultar(IServiceProvider provedor, Func<AppDbContext, Task> verificacao)
    {
        using var scope = provedor.CreateScope();
        await verificacao(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private sealed class GeradorQueFalha : IGeradorVouchers
    {
        public Task<int> GerarAsync(Guid transacaoId, CancellationToken ct = default) =>
            throw new InvalidOperationException("falha simulada");
    }
}
