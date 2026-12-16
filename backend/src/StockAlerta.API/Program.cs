using Microsoft.EntityFrameworkCore;
using StockAlerta.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddDbContext<StockAlertaDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("StockAlerta")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

// Permite iniciar la API desde WebApplicationFactory en las pruebas.
public partial class Program { }
