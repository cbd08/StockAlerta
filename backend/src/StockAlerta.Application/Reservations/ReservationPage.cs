namespace StockAlerta.Application.Reservations;

public sealed class ReservationItem
{
    public Guid Id { get; init; }
    public Guid ProductId { get; init; }
    public required string ProductName { get; init; }
    public required string Sku { get; init; }
    public Guid CreatedById { get; init; }
    public required string CustomerName { get; init; }
    public required string Channel { get; init; }
    public int Quantity { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? ClosedAt { get; init; }
}

public sealed record ReservationPage(IReadOnlyList<ReservationItem> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
