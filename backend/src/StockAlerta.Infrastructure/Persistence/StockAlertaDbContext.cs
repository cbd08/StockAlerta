using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockAlerta.Domain.Entities;

namespace StockAlerta.Infrastructure.Persistence;

public sealed class StockAlertaDbContext(DbContextOptions<StockAlertaDbContext> options)
    : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    // El producto se cargó con seguimiento en este contexto antes de llamar a Product.Reserve.
    public async Task SaveNewReservationAsync(Reservation reservation, CancellationToken ct = default)
    {
        var product = Products.Local.SingleOrDefault(p => p.Id == reservation.ProductId);
        if (product is null || !Entry(product).Property(p => p.ReservedStock).IsModified)
            throw new InvalidOperationException("La reserva requiere un cambio de stock en el producto.");

        // Si la inserción falla, al salir del bloque se revierte también la actualización.
        await using var transaction = await Database.BeginTransactionAsync(ct);
        await SaveChangesAsync(ct);
        Reservations.Add(reservation);
        await SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureProduct(modelBuilder.Entity<Product>());
        ConfigureUser(modelBuilder.Entity<User>());
        ConfigureReservation(modelBuilder.Entity<Reservation>());
    }

    private static void ConfigureProduct(EntityTypeBuilder<Product> product)
    {
        product.ToTable("Products", table =>
        {
            table.HasCheckConstraint("CK_Products_Stock",
                """ "ReservedStock" >= 0 AND "PhysicalStock" >= "ReservedStock" """);
            table.HasCheckConstraint("CK_Products_Version", """ "Version" > 0 """);
        });
        product.Property(p => p.Sku).HasMaxLength(40);
        product.Property(p => p.Name).HasMaxLength(160);
        product.HasIndex(p => p.Sku).IsUnique();
        product.Property(p => p.Version).IsConcurrencyToken();
        product.Ignore(p => p.AvailableStock);
    }

    private static void ConfigureUser(EntityTypeBuilder<User> user)
    {
        user.ToTable("Users", table =>
        {
            table.HasCheckConstraint("CK_Users_Role", """ "Role" IN ('Administrador', 'Vendedor') """);
            table.HasCheckConstraint("CK_Users_Email", """ "Email" = lower(btrim("Email")) AND "Email" <> '' """);
        });
        user.Property(u => u.Email).HasMaxLength(254);
        user.HasIndex(u => u.Email).IsUnique();
        user.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
    }

    private static void ConfigureReservation(EntityTypeBuilder<Reservation> reservation)
    {
        reservation.ToTable("Reservations", table =>
        {
            table.HasCheckConstraint("CK_Reservations_Quantity", """ "Quantity" > 0 """);
            table.HasCheckConstraint("CK_Reservations_Expiry", """ "ExpiresAt" > "CreatedAt" """);
            table.HasCheckConstraint("CK_Reservations_Closure", """
                ("Status" = 'Pending' AND "ClosedAt" IS NULL)
                OR ("Status" IN ('Confirmed', 'Cancelled') AND "ClosedAt" IS NOT NULL
                    AND "ClosedAt" >= "CreatedAt" AND ("Status" = 'Cancelled' OR "ClosedAt" < "ExpiresAt"))
                """);
        });
        reservation.Property(r => r.CustomerName).HasMaxLength(120);
        reservation.Property(r => r.Channel).HasMaxLength(40);
        reservation.Property(r => r.Status).HasConversion<string>().HasMaxLength(16).IsConcurrencyToken();

        reservation.HasOne<Product>().WithMany().HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Restrict);
        reservation.HasOne<User>().WithMany().HasForeignKey(r => r.CreatedById).OnDelete(DeleteBehavior.Restrict);

        reservation.HasIndex(r => new { r.Status, r.ExpiresAt });
        reservation.HasIndex(r => new { r.ProductId, r.CreatedAt });
        reservation.HasIndex(r => new { r.Channel, r.CreatedAt });
        reservation.HasIndex(r => new { r.CreatedAt, r.Id });
    }
}
