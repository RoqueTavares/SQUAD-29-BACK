using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RSIV.Api.Errors;
using RSIV.Application.Auth;
using RSIV.Application.Canais;
using RSIV.Application.Campanhas;
using RSIV.Application.Lojas;
using RSIV.Application.Usuarios;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddTratamentoDeErros();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IClienteService, ClienteService>();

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
