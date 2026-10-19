using Microsoft.EntityFrameworkCore;
using RSIV.Application.Canais;
using RSIV.Application.Lojas;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<ILojaService, LojaService>();
builder.Services.AddScoped<ICanalService, CanalService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();
