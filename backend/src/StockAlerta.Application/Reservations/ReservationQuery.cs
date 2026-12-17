using System.ComponentModel.DataAnnotations;

namespace StockAlerta.Application.Reservations;

public sealed class ReservationQuery
{
    public Guid? ProductId { get; init; }

    [MaxLength(160, ErrorMessage = "La búsqueda admite hasta 160 caracteres.")]
    public string? Search { get; init; }

    [MaxLength(40, ErrorMessage = "El canal admite hasta 40 caracteres.")]
    public string? Channel { get; init; }

    [Required, RegularExpression("all|pending|expired|confirmed|cancelled",
        ErrorMessage = "Usa all, pending, expired, confirmed o cancelled.")]
    public string Status { get; init; } = "all";

    [Required, RegularExpression("createdAt|expiresAt|productName|quantity|customerName|channel",
        ErrorMessage = "Ordena por createdAt, expiresAt, productName, quantity, customerName o channel.")]
    public string SortBy { get; init; } = "createdAt";

    [Required, RegularExpression("asc|desc", ErrorMessage = "Usa asc o desc.")]
    public string Direction { get; init; } = "desc";

    [Range(1, int.MaxValue, ErrorMessage = "La página debe ser mayor que cero.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre 1 y 100.")]
    public int PageSize { get; init; } = 10;
}
