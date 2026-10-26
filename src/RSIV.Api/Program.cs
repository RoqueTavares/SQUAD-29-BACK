using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RSIV.Api.Errors;
using RSIV.Application.Auth;
using RSIV.Application.CamposParametro;
using RSIV.Application.Campanhas;
using RSIV.Application.Solicitacoes;
using RSIV.Application.TiposBeneficio;
using RSIV.Application.TiposRegra;
using RSIV.Application.Usuarios;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Seed;
using RSIV.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddTratamentoDeErros();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key não configurada.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"]!;
var jwtAudience = builder.Configuration["Jwt:Audience"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        options.Events = TratamentoDeErrosExtensions.EventosJwtPadronizados();
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICampanhaService, CampanhaService>();
builder.Services.AddScoped<ICampanhaPublicacaoValidator, CampanhaPublicacaoValidator>();
builder.Services.AddScoped<IRestricaoCampanhaService, RestricaoCampanhaService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<ISolicitacaoConsultaService, SolicitacaoConsultaService>();
builder.Services.AddScoped<ISolicitacaoDecisaoService, SolicitacaoDecisaoService>();
builder.Services.AddScoped<ITipoBeneficioService, TipoBeneficioService>();
builder.Services.AddScoped<ITipoRegraService, TipoRegraService>();
builder.Services.AddScoped<ICampoParametroService, CampoParametroService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await AdministradorInicialSeeder.ExecutarAsync(
        scope.ServiceProvider.GetRequiredService<AppDbContext>(),
        app.Configuration,
        app.Logger);
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
await app.RunAsync();
