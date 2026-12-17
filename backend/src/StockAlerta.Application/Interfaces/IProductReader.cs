using StockAlerta.Application.Products;

namespace StockAlerta.Application.Interfaces;

public interface IProductReader
{
    Task<ProductPage> ListAsync(ProductQuery query, CancellationToken ct);
    Task<ProductItem?> GetAsync(Guid id, CancellationToken ct);
}
