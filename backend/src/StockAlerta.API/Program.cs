using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StockAlerta.API;
using StockAlerta.API.Authentication;
using StockAlerta.Application.Interfaces;
using StockAlerta.Application.Services;
using StockAlerta.Domain.Entities;
using StockAlerta.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    var problem = context.ProblemDetails;
    if (problem is not HttpValidationProblemDetails)
        problem.Extensions.TryAdd("errors", new Dictionary<string, string[]>());
    problem.Title = problem.Status switch
    {
        401 when context.HttpContext.Request.Path != "/api/auth/login" => "Inicia sesión con un token válido.",
        403 => "Tu rol no permite realizar esta acción.",
        429 => "Demasiados intentos. Espera un minuto antes de volver a intentarlo.",
        _ => problem.Title
    };
});
builder.Services.AddDbContext<StockAlertaDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("StockAlerta")));
builder.Services.AddScoped<IStockStore, StockStore>();
builder.Services.AddScoped<IProductReader, ProductReader>();
builder.Services.AddScoped<IReservationReader, ReservationReader>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AccountPasswords>();

var tokens = new JwtTokens(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(tokens);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = tokens.Validation;
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var principal = context.Principal!;
                if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var id) || id == Guid.Empty ||
                    string.IsNullOrWhiteSpace(principal.FindFirst("email")?.Value) ||
                    !(principal.IsInRole(nameof(UserRole.Administrador)) || principal.IsInRole(nameof(UserRole.Vendedor))))
                    context.Fail("El token no contiene una identidad válida.");

                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(
    new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
await app.InitializeDemoAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();
public partial class Program { }
