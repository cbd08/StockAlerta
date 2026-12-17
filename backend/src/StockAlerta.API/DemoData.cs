using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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
        await db.GetService<IHistoryRepository>().CreateIfNotExistsAsync();
        await db.Database.MigrateAsync();

        await AddUserAsync("admin@stockalerta.test", "AdminDemo!2026", UserRole.Administrador);
        await AddUserAsync("vendedor@stockalerta.test", "VentaDemo!2026", UserRole.Vendedor);
        await db.SaveChangesAsync();
        await AddInventoryAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow());

        async Task AddUserAsync(string email, string password, UserRole role)
        {
            if (!await db.Users.AnyAsync(u => u.Email == email))
                db.Users.Add(new User(email, passwords.Hash(email, password), role));
        }
    }

    private static async Task AddInventoryAsync(StockAlertaDbContext db, DateTimeOffset now)
    {
        if (await db.Products.AnyAsync()) return;

        var sellerId = await db.Users.Where(u => u.Email == "vendedor@stockalerta.test")
            .Select(u => u.Id).SingleAsync();
        var keyboard = new Product("TEC-001", "Teclado mecánico", 5);
        var mouse = new Product("MOU-001", "Mouse inalámbrico", 8);
        var webcam = new Product("CAM-001", "Cámara web HD", 2);

        db.Products.AddRange(keyboard, mouse, webcam,
            new Product("TEC-002", "Teclado compacto", 12),
            new Product("MON-001", "Monitor de 24 pulgadas", 3),
            new Product("MON-002", "Monitor de 27 pulgadas", 0),
            new Product("AUD-001", "Audífonos con micrófono", 9),
            new Product("CAB-001", "Cable USB-C", 22),
            new Product("CAB-002", "Cable HDMI", 7),
            new Product("HUB-001", "Adaptador multipuerto", 1),
            new Product("SSD-001", "Disco externo de 1 TB", 4),
            new Product("SOP-001", "Soporte para laptop", 6));

        db.Reservations.AddRange(
            keyboard.Reserve(sellerId, "Lucía", "WhatsApp", 3, now.AddHours(8), now),
            mouse.Reserve(sellerId, "Diego", "Tienda", 2, now.AddDays(1), now),
            webcam.Reserve(sellerId, "Rosa", "WhatsApp", 2, now.AddHours(-1), now.AddHours(-3)));
        await db.SaveChangesAsync();
    }
}
