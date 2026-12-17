using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using StockAlerta.Application.Interfaces;
using StockAlerta.Application.Products;
using StockAlerta.Domain.Entities;

namespace StockAlerta.Infrastructure.Persistence;

public sealed class ProductReader(StockAlertaDbContext db) : IProductReader
{
    private static readonly Expression<Func<Product, ProductItem>> ToItem = p =>
        new ProductItem(p.Id, p.Sku, p.Name, p.PhysicalStock, p.ReservedStock, p.Version);

    public Task<ProductItem?> GetAsync(Guid id, CancellationToken ct) =>
        db.Products.AsNoTracking().Where(p => p.Id == id).Select(ToItem).SingleOrDefaultAsync(ct);

    public async Task<ProductPage> ListAsync(ProductQuery query, CancellationToken ct)
    {
        var products = Filter(db.Products.AsNoTracking(), query);
        var totals = await products.GroupBy(p => 1).Select(group => new
        {
            Count = group.Count(),
            Physical = group.Sum(p => (long)p.PhysicalStock),
            Reserved = group.Sum(p => (long)p.ReservedStock),
            Low = group.Count(p => p.PhysicalStock > p.ReservedStock &&
                                   p.PhysicalStock - p.ReservedStock <= ProductItem.LowStockThreshold),
            Empty = group.Count(p => p.PhysicalStock == p.ReservedStock)
        }).SingleOrDefaultAsync(ct);

        if (totals is null)
            return new ProductPage([], query.Page, query.PageSize, 0, new StockSummary(0, 0, 0, 0));

        var summary = new StockSummary(totals.Physical, totals.Reserved, totals.Low, totals.Empty);
        var offset = (long)(query.Page - 1) * query.PageSize;
        if (offset >= totals.Count)
            return new ProductPage([], query.Page, query.PageSize, totals.Count, summary);

        var items = await Order(products, query)
            .Skip((int)offset)
            .Take(query.PageSize)
            .Select(ToItem)
            .ToListAsync(ct);

        return new ProductPage(items, query.Page, query.PageSize, totals.Count, summary);
    }

    private static IQueryable<Product> Filter(IQueryable<Product> products, ProductQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            var pattern = $"%{term}%";
            products = products.Where(p => EF.Functions.ILike(p.Name, pattern, "!") ||
                                           EF.Functions.ILike(p.Sku, pattern, "!"));
        }

        return query.Availability switch
        {
            "available" => products.Where(p => p.PhysicalStock > p.ReservedStock),
            "low" => products.Where(p => p.PhysicalStock > p.ReservedStock &&
                                         p.PhysicalStock - p.ReservedStock <= ProductItem.LowStockThreshold),
            "outOfStock" => products.Where(p => p.PhysicalStock == p.ReservedStock),
            _ => products
        };
    }

    private static IOrderedQueryable<Product> Order(IQueryable<Product> products, ProductQuery query)
    {
        IOrderedQueryable<Product> By<TKey>(Expression<Func<Product, TKey>> key) =>
            query.Direction == "desc" ? products.OrderByDescending(key) : products.OrderBy(key);

        var ordered = query.SortBy switch
        {
            "sku" => By(p => p.Sku),
            "physicalStock" => By(p => p.PhysicalStock),
            "reservedStock" => By(p => p.ReservedStock),
            "availableStock" => By(p => p.PhysicalStock - p.ReservedStock),
            _ => By(p => p.Name)
        };

        return query.SortBy == "sku" ? ordered : ordered.ThenBy(p => p.Sku);
    }
}
