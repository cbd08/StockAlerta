using Microsoft.EntityFrameworkCore;
using Npgsql;
using StockAlerta.Domain.Entities;

namespace StockAlerta.IntegrationTests;

public sealed class InventoryTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);

    private async Task<(Guid ProductId, Guid SellerId)> CreateInventoryAsync()
    {
        await using var db = postgres.CreateContext();
        var product = new Product(Guid.NewGuid().ToString("N"), "Teclado", 5);
        var seller = new User($"{Guid.NewGuid():N}@example.test", "test-only-hash", UserRole.Vendedor);
        db.AddRange(product, seller);
        await db.SaveChangesAsync();
        return (product.Id, seller.Id);
    }

    [Fact]
    public async Task Confirm_DeductsPhysicalAndReservedStockOnlyOnce()
    {
        var (id, seller) = await CreateInventoryAsync();
        await using var db = postgres.CreateContext();
        var product = await db.Products.SingleAsync(p => p.Id == id);
        var reservation = product.Reserve(seller, "Luis", "Web", 3, Now.AddHours(1), Now);
        await db.SaveNewReservationAsync(reservation);

        db.ChangeTracker.Clear();
        product = await db.Products.SingleAsync(p => p.Id == id);
        reservation = await db.Reservations.SingleAsync(r => r.ProductId == id);
        Assert.Equal((5, 3, 2), (product.PhysicalStock, product.ReservedStock, product.AvailableStock));
        product.Confirm(reservation, Now.AddMinutes(5));
        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
        product = await db.Products.SingleAsync(p => p.Id == id);
        reservation = await db.Reservations.SingleAsync(r => r.ProductId == id);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Throws<InvalidOperationException>(() => product.Confirm(reservation, Now.AddMinutes(6)));
        Assert.Throws<InvalidOperationException>(() => product.Cancel(reservation, Now.AddMinutes(6)));
        Assert.Equal((2, 0, 2), (product.PhysicalStock, product.ReservedStock, product.AvailableStock));
        Assert.Equal(3L, product.Version);
    }

    [Fact]
    public async Task ExpiredReservation_BlocksConfirmationAndHoldsStockUntilCancellation()
    {
        var (id, seller) = await CreateInventoryAsync();
        await using var db = postgres.CreateContext();
        var product = await db.Products.SingleAsync(p => p.Id == id);
        var expiry = Now.AddMinutes(10);
        var reservation = product.Reserve(seller, "Ana", "Tienda", 5, expiry, Now);
        await db.SaveNewReservationAsync(reservation);

        Assert.True(reservation.IsExpired(expiry));
        Assert.Throws<InvalidOperationException>(() => product.Confirm(reservation, expiry));
        Assert.Equal(0, product.AvailableStock);

        product.Cancel(reservation, expiry);
        Assert.Throws<InvalidOperationException>(() => product.Cancel(reservation, expiry));
        await db.SaveChangesAsync();

        await using var check = postgres.CreateContext();
        var saved = await check.Products.SingleAsync(p => p.Id == id);
        Assert.Equal((5, 0, 5), (saved.PhysicalStock, saved.ReservedStock, saved.AvailableStock));
        Assert.Equal(ReservationStatus.Cancelled,
            (await check.Reservations.SingleAsync(r => r.ProductId == id)).Status);
    }

    [Fact]
    public async Task TwoWritersWithSameVersion_OnlyOneReservationSurvives()
    {
        var (id, seller) = await CreateInventoryAsync();
        await using var first = postgres.CreateContext();
        await using var second = postgres.CreateContext();
        var a = await first.Products.SingleAsync(p => p.Id == id);
        var b = await second.Products.SingleAsync(p => p.Id == id);

        var firstReservation = a.Reserve(seller, "Ana", "Web", 4, Now.AddHours(1), Now);
        var secondReservation = b.Reserve(seller, "Luis", "Tienda", 4, Now.AddHours(1), Now);
        await first.SaveNewReservationAsync(firstReservation);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveNewReservationAsync(secondReservation));

        await using var check = postgres.CreateContext();
        var saved = await check.Products.SingleAsync(p => p.Id == id);
        Assert.Equal((4, 1, 2L), (saved.ReservedStock, saved.AvailableStock, saved.Version));
        Assert.Equal("Ana", (await check.Reservations.SingleAsync(r => r.ProductId == id)).CustomerName);
    }

    [Fact]
    public async Task MissingSeller_OnSecondWrite_RollsBackProductAndReservation()
    {
        var (id, _) = await CreateInventoryAsync();
        await using var db = postgres.CreateContext();
        var product = await db.Products.SingleAsync(p => p.Id == id);
        var missingSeller = Guid.NewGuid();
        var reservation = product.Reserve(missingSeller, "Ana", "Web", 2, Now.AddHours(1), Now);
        var successfulWrites = 0;
        db.SavedChanges += (_, args) => successfulWrites += args.EntitiesSavedCount;

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveNewReservationAsync(reservation));
        Assert.Equal(1, successfulWrites);
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);

        await using var check = postgres.CreateContext();
        var saved = await check.Products.SingleAsync(p => p.Id == id);
        Assert.Equal((0, 1L), (saved.ReservedStock, saved.Version));
        Assert.False(await check.Reservations.AnyAsync(r => r.ProductId == id));
    }

    [Fact]
    public async Task Database_RejectsReservedStockAbovePhysicalStock()
    {
        var (id, _) = await CreateInventoryAsync();
        await using var db = postgres.CreateContext();
        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Products.Where(p => p.Id == id).ExecuteUpdateAsync(update =>
                update.SetProperty(p => p.ReservedStock, 6)));
        Assert.Equal("CK_Products_Stock", error.ConstraintName);
    }
}
