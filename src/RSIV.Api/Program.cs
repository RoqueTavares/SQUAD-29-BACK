using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using System.Text.Json.Serialization;
using RSIV.Api.Errors;
using RSIV.Api.Saude;
using RSIV.Api.Seguranca;
using RSIV.Api.Workers;
using RSIV.Application.Auth;
using RSIV.Application.CamposParametro;
using RSIV.Application.Canais;
using RSIV.Application.Clientes;
using RSIV.Application.Campanhas;
using RSIV.Application.Canais;
using RSIV.Application.GruposLojas;
using RSIV.Application.Lojas;
using RSIV.Application.Solicitacoes;
using RSIV.Application.Vendas;
using RSIV.Application.Vouchers;
using RSIV.Application.TiposBeneficio;
using RSIV.Application.TiposRegra;
using RSIV.Application.Logs;
using RSIV.Application.Usuarios;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Seed;
using RSIV.Infrastructure.Services;
using RSIV.Domain;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Campanhas.Avaliadores;

var builder = WebApplication.CreateBuilder(args);

// Corpos de requisição desta API são pequenos (JSON); limita para reduzir abuso.
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_048_576);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddTratamentoDeErros();
builder.Services.AddOpenApi();

builder.Services.AddHealthChecks()
    .AddCheck<BancoDadosHealthCheck>("banco");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Tenant da requisição (definido pela autenticação) ou do escopo do worker. Deve vir antes do AppDbContext ser usado.
builder.Services.AddScoped<ITenantContext, TenantContext>();

builder.Services.AddAutenticacao(builder.Configuration);
builder.Services.AddAutorizacaoRsiv();
builder.Services.AddCorsFrontend(builder.Configuration);
builder.Services.AddLimitacaoDeTentativas(builder.Configuration);

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICampanhaService, CampanhaService>();
builder.Services.AddScoped<ICampanhaDesempenhoService, CampanhaDesempenhoService>();
builder.Services.AddScoped<ICampanhaRegraService, CampanhaRegraService>();
builder.Services.AddScoped<IAvaliadorRegra, AvaliadorValorMinimo>();
builder.Services.AddScoped<IAvaliadorRegra, AvaliadorItemEspecifico>();
builder.Services.AddScoped<IAvaliadorRegra, AvaliadorCategoria>();
builder.Services.AddScoped<MotorDeRegras>();
builder.Services.AddScoped<ICampanhaPublicacaoValidator, CampanhaPublicacaoValidator>();
builder.Services.AddScoped<IRestricaoCampanhaService, RestricaoCampanhaService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<ISolicitacaoConsultaService, SolicitacaoConsultaService>();
builder.Services.AddScoped<ISolicitacaoDecisaoService, SolicitacaoDecisaoService>();
builder.Services.AddScoped<ITipoBeneficioService, TipoBeneficioService>();
builder.Services.AddScoped<ITipoRegraService, TipoRegraService>();
builder.Services.AddScoped<ICampoParametroService, CampoParametroService>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IGrupoLojasService, GrupoLojasService>();
builder.Services.AddScoped<ILojaService, LojaService>();
builder.Services.AddScoped<ICanalService, CanalService>();
builder.Services.AddScoped<ICampanhaVouchersService, CampanhaVouchersService>();

// Vendas e vouchers (B26-B31)
builder.Services.AddScoped<ValidadorRestricoes>();
builder.Services.AddScoped<IVoucherValidador, VoucherValidador>();
builder.Services.AddScoped<IVoucherResgateService, VoucherResgateService>();
builder.Services.AddScoped<ITransacaoService, TransacaoService>();
builder.Services.AddScoped<IGeradorVouchers, GeradorVouchers>();
builder.Services.AddScoped<IVoucherConsultaService, VoucherConsultaService>();
builder.Services.AddScoped<IVoucherValidacaoService, VoucherValidacaoService>();
builder.Services.AddScoped<IVoucherCancelamentoService, VoucherCancelamentoService>();
builder.Services.AddSingleton(builder.Configuration.GetSection(FilaVouchersOptions.Secao).Get<FilaVouchersOptions>() ?? new FilaVouchersOptions());
builder.Services.AddSingleton<IProcessadorJobsVoucher, ProcessadorJobsVoucher>();
builder.Services.AddHostedService<GeracaoVoucherWorker>();

// Expiração automática de vouchers (B38)
builder.Services.AddScoped<IVoucherStatusService, VoucherStatusService>();
builder.Services.AddHostedService<ExpiracaoVoucherWorker>();
// Log de operacoes
builder.Services.AddScoped<ILogOperacaoService, LogOperacaoService>();
builder.Services.AddScoped<ILogConsultaService, LogOperacaoService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // A imagem de runtime não tem o SDK (dotnet ef): a API aplica as migrations ao subir quando habilitado.
    if (app.Configuration.GetValue("Database:MigrarAoIniciar", false) && db.Database.IsRelational())
        await db.Database.MigrateAsync();

    // Seeders rodam dentro do tenant inicial: o escopo começa em modo sistema só para localizá-lo/criá-lo.
    var tenantContexto = scope.ServiceProvider.GetRequiredService<ITenantContext>();
    tenantContexto.UsarSistema();
    var tenantInicialId = await TenantInicialSeeder.ExecutarAsync(db, app.Configuration, app.Logger);
    if (tenantInicialId is { } tenantId)
    {
        tenantContexto.Definir(tenantId);

        await AdministradorInicialSeeder.ExecutarAsync(db, app.Configuration, app.Logger);
        await ChaveApiInicialSeeder.ExecutarAsync(db, app.Configuration, app.Logger);

        // Dados de demonstração são opcionais: uma falha aqui não pode derrubar a API.
        try
        {
            await DadosDemonstracaoSeeder.ExecutarAsync(db, app.Configuration, app.Logger);
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "Falha ao criar os dados de demonstração; a API continua sem eles.");
        }
    }
}

app.UseExceptionHandler();

app.Use(async (contexto, proximo) =>
{
    var cabecalhos = contexto.Response.Headers;
    cabecalhos["X-Content-Type-Options"] = "nosniff";
    cabecalhos["X-Frame-Options"] = "DENY";
    cabecalhos["Referrer-Policy"] = "no-referrer";
    cabecalhos["Cache-Control"] = "no-store";
    await proximo();
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
    if (app.Configuration.GetValue("Https:Redirecionar", true))
        app.UseHttpsRedirection();
}

app.UseCors(SegurancaExtensions.PoliticaFrontend);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Sondas para orquestrador/compose: "live" só indica que o processo responde; "ready" também exige o banco.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapControllers();
await app.RunAsync();

