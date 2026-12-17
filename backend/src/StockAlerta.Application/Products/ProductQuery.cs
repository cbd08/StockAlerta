using System.ComponentModel.DataAnnotations;

namespace StockAlerta.Application.Products;

public sealed class ProductQuery
{
    [MaxLength(160, ErrorMessage = "La búsqueda admite hasta 160 caracteres.")]
    public string? Search { get; init; }

    [Required, RegularExpression("all|available|low|outOfStock", ErrorMessage = "Usa all, available, low u outOfStock.")]
    public string Availability { get; init; } = "all";

    [Required, RegularExpression("sku|name|physicalStock|reservedStock|availableStock",
        ErrorMessage = "Ordena por sku, name, physicalStock, reservedStock o availableStock.")]
    public string SortBy { get; init; } = "name";

    [Required, RegularExpression("asc|desc", ErrorMessage = "Usa asc o desc.")]
    public string Direction { get; init; } = "asc";

    [Range(1, int.MaxValue, ErrorMessage = "La página debe ser mayor que cero.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre 1 y 100.")]
    public int PageSize { get; init; } = 10;
}
