namespace StockAlerta.Application.Products;

public sealed record ProductItem(Guid Id, string Sku, string Name, int PhysicalStock, int ReservedStock, long Version)
{
    public const int LowStockThreshold = 3;

    public int AvailableStock => PhysicalStock - ReservedStock;

    public string StockStatus => AvailableStock switch
    {
        0 => "outOfStock",
        <= LowStockThreshold => "low",
        _ => "normal"
    };
}

public sealed record StockSummary(
    long PhysicalStock, long ReservedStock, int LowStockProducts, int OutOfStockProducts)
{
    public long AvailableStock => PhysicalStock - ReservedStock;
}

public sealed record ProductPage(
    IReadOnlyList<ProductItem> Items, int Page, int PageSize, int TotalCount, StockSummary Summary)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
