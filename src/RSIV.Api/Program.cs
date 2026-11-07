using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using RSIV.Api.Errors;
using RSIV.Api.Seguranca;
using RSIV.Api.Workers;
using RSIV.Application.Auth;
using RSIV.Application.CamposParametro;
using RSIV.Application.Clientes;
using RSIV.Application.Campanhas;
using RSIV.Application.GruposLojas;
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
using RSIV.Domain.Campanhas;
using RSIV.Domain.Campanhas.Avaliadores;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddTratamentoDeErros();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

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
builder.Services.AddSingleton<FilaGeracaoVoucher>();
builder.Services.AddSingleton<IFilaGeracaoVoucher>(sp => sp.GetRequiredService<FilaGeracaoVoucher>());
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
    await AdministradorInicialSeeder.ExecutarAsync(
        scope.ServiceProvider.GetRequiredService<AppDbContext>(),
        app.Configuration,
        app.Logger);

    await DadosDemonstracaoSeeder.ExecutarAsync(
        scope.ServiceProvider.GetRequiredService<AppDbContext>(),
        app.Configuration,
        app.Logger);
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    await AdministradorInicialSeeder.ExecutarAsync(db, app.Configuration, app.Logger);
    await ChaveApiInicialSeeder.ExecutarAsync(db, app.Configuration, app.Logger);
}

app.UseExceptionHandler();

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

app.MapControllers();
await app.RunAsync();

