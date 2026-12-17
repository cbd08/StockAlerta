using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using StockAlerta.Application.Interfaces;
using StockAlerta.Application.Reservations;
using StockAlerta.Domain.Entities;

namespace StockAlerta.Infrastructure.Persistence;

public sealed class ReservationReader(StockAlertaDbContext db, TimeProvider clock) : IReservationReader
{
    public Task<ReservationItem?> GetAsync(Guid id, CancellationToken ct) =>
        Project(db.Reservations.Where(r => r.Id == id), clock.GetUtcNow()).SingleOrDefaultAsync(ct);

    public async Task<ReservationPage> ListAsync(ReservationQuery query, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var rows = db.Reservations.AsNoTracking();
        if (query.ProductId is Guid productId)
            rows = rows.Where(r => r.ProductId == productId);

        if (!string.IsNullOrWhiteSpace(query.Channel))
        {
            var channel = query.Channel.Trim().ToLowerInvariant();
            rows = rows.Where(r => r.Channel.ToLower() == channel);
        }

        rows = query.Status switch
        {
            "pending" => rows.Where(r => r.Status == ReservationStatus.Pending && r.ExpiresAt > now),
            "expired" => rows.Where(r => r.Status == ReservationStatus.Pending && r.ExpiresAt <= now),
            "confirmed" => rows.Where(r => r.Status == ReservationStatus.Confirmed),
            "cancelled" => rows.Where(r => r.Status == ReservationStatus.Cancelled),
            _ => rows
        };

        var results = Project(rows, now);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            var pattern = $"%{term}%";
            results = results.Where(r => EF.Functions.ILike(r.ProductName, pattern, "!") ||
                                         EF.Functions.ILike(r.Sku, pattern, "!") ||
                                         EF.Functions.ILike(r.CustomerName, pattern, "!"));
        }

        var total = await results.CountAsync(ct);
        var offset = (long)(query.Page - 1) * query.PageSize;
        if (offset >= total)
            return new ReservationPage([], query.Page, query.PageSize, total);

        var items = await Order(results, query).ThenBy(r => r.Id)
            .Skip((int)offset).Take(query.PageSize).ToListAsync(ct);
        return new ReservationPage(items, query.Page, query.PageSize, total);
    }

    private IQueryable<ReservationItem> Project(IQueryable<Reservation> rows, DateTimeOffset now) =>
        from r in rows
        join p in db.Products on r.ProductId equals p.Id
        select new ReservationItem
        {
            Id = r.Id,
            ProductId = p.Id,
            ProductName = p.Name,
            Sku = p.Sku,
            CreatedById = r.CreatedById,
            CustomerName = r.CustomerName,
            Channel = r.Channel,
            Quantity = r.Quantity,
            Status = r.Status == ReservationStatus.Cancelled ? "cancelled" :
                     r.Status == ReservationStatus.Confirmed ? "confirmed" :
                     r.ExpiresAt <= now ? "expired" : "pending",
            CreatedAt = r.CreatedAt,
            ExpiresAt = r.ExpiresAt,
            ClosedAt = r.ClosedAt
        };

    private static IOrderedQueryable<ReservationItem> Order(IQueryable<ReservationItem> rows, ReservationQuery query)
    {
        IOrderedQueryable<ReservationItem> By<TKey>(Expression<Func<ReservationItem, TKey>> key) =>
            query.Direction == "asc" ? rows.OrderBy(key) : rows.OrderByDescending(key);

        return query.SortBy switch
        {
            "expiresAt" => By(r => r.ExpiresAt),
            "productName" => By(r => r.ProductName),
            "quantity" => By(r => r.Quantity),
            "customerName" => By(r => r.CustomerName),
            "channel" => By(r => r.Channel),
            _ => By(r => r.CreatedAt)
        };
    }
}
