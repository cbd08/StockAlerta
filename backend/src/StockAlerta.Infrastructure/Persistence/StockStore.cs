using Microsoft.EntityFrameworkCore;
using StockAlerta.Application.Interfaces;
using StockAlerta.Domain.Entities;

namespace StockAlerta.Infrastructure.Persistence;

public sealed class StockStore(StockAlertaDbContext db) : IStockStore
{
    public Task<User?> FindUserAsync(string normalizedEmail, CancellationToken ct) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == normalizedEmail, ct);

    public async Task<(Reservation Reservation, Product Product)?> FindReservationAsync(Guid id, CancellationToken ct)
    {
        var row = await (from r in db.Reservations
                         join p in db.Products on r.ProductId equals p.Id
                         where r.Id == id
                         select new { Reservation = r, Product = p }).SingleOrDefaultAsync(ct);
        return row is null ? null : (row.Reservation, row.Product);
    }

    public Task<Product?> FindProductAsync(Guid id, CancellationToken ct) =>
        db.Products.SingleOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> TrySaveNewReservationAsync(Reservation reservation, CancellationToken ct) =>
        TrySaveAsync(() => db.SaveNewReservationAsync(reservation, ct));

    public Task<bool> TrySaveChangesAsync(CancellationToken ct) =>
        TrySaveAsync(() => db.SaveChangesAsync(ct));

    private static async Task<bool> TrySaveAsync(Func<Task> save)
    {
        try
        {
            await save();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
