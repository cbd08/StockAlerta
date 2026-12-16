using Microsoft.EntityFrameworkCore;
using StockAlerta.API.Authentication;
using StockAlerta.Domain.Entities;
using StockAlerta.Infrastructure.Persistence;

namespace StockAlerta.API;

internal static class DemoData
{
    public static async Task InitializeDemoAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Demo:Enabled")) return;
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Los usuarios de demostración solo se permiten en Development.");
        if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("StockAlerta")))
            throw new InvalidOperationException("Configura ConnectionStrings__StockAlerta para activar la demo.");

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StockAlertaDbContext>();
        var passwords = scope.ServiceProvider.GetRequiredService<AccountPasswords>();
        await db.Database.MigrateAsync();

        await AddUserAsync("admin@stockalerta.test", "AdminDemo!2026", UserRole.Administrador);
        await AddUserAsync("vendedor@stockalerta.test", "VentaDemo!2026", UserRole.Vendedor);
        await db.SaveChangesAsync();

        async Task AddUserAsync(string email, string password, UserRole role)
        {
            if (!await db.Users.AnyAsync(u => u.Email == email))
                db.Users.Add(new User(email, passwords.Hash(email, password), role));
        }
    }
}
